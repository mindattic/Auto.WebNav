using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AutoWebNav;

/// <summary>
/// A connection to one page over the DevTools port its browser has open on 127.0.0.1. What
/// <see cref="CdpBrowserSurface"/> drives a page with, and what a session recording listens over. It lasts
/// as long as the page: a reload or a navigation keeps it, closing the page ends it.
/// </summary>
public sealed class CdpConnection : IDisposable
{
    /// <summary>How long a call may take before it fails: a page showing a native dialog never answers.</summary>
    public static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(30);

    private readonly ClientWebSocket socket = new();
    private readonly ConcurrentDictionary<int, TaskCompletionSource<JsonObject>> pending = new();
    private readonly SemaphoreSlim sending = new(1, 1);
    private readonly CancellationTokenSource stopping = new();
    private readonly TaskCompletionSource completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Action<string, JsonObject> onEvent;
    private IReadOnlyList<string> documentScripts = [];
    private int lastId;

    private CdpConnection(string targetId, string targetUrl, Action<string, JsonObject> onEvent)
    {
        TargetId = targetId;
        TargetUrl = targetUrl;
        this.onEvent = onEvent;
    }

    public string TargetId { get; }

    /// <summary>The page's URL when it was connected to.</summary>
    public string TargetUrl { get; }

    /// <summary>Completes when the page has closed, the browser has gone, or this was disposed. Never faults.</summary>
    public Task Completion => completion.Task;

    /// <summary>Connects to the page whose DevTools target id is <paramref name="targetId"/>.</summary>
    /// <param name="port">A DevTools port on 127.0.0.1.</param>
    /// <param name="targetId">The target's id, as <c>/json/list</c> gives it.</param>
    /// <param name="onEvent">Each event of the page itself (not of its cross-site frames): method and
    /// parameters. Runs on the read loop, so it must not block or wait for a call's answer.</param>
    /// <param name="ct">Cancels connecting, not the connection.</param>
    public static Task<CdpConnection> ToTargetAsync(int port, string targetId, Action<string, JsonObject> onEvent, CancellationToken ct) =>
        ConnectAsync(port, t => (string?)t["id"] == targetId, $"has the target id {targetId}", onEvent, ct);

    /// <summary>Connects to the first page whose URL contains <paramref name="urlContains"/>. Throws when
    /// none does; it never settles for another page.</summary>
    /// <inheritdoc cref="ToTargetAsync"/>
    public static Task<CdpConnection> ToPageAsync(int port, string urlContains, Action<string, JsonObject> onEvent, CancellationToken ct) =>
        ConnectAsync(port,
            t => (string?)t["type"] == "page" && ((string?)t["url"] ?? "").Contains(urlContains, StringComparison.OrdinalIgnoreCase),
            $"has a URL containing \"{urlContains}\"", onEvent, ct);

    private static async Task<CdpConnection> ConnectAsync(
        int port, Func<JsonObject, bool> match, string wanted, Action<string, JsonObject> onEvent, CancellationToken ct)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        var targets = await http.GetFromJsonAsync<JsonArray>($"http://127.0.0.1:{port}/json/list", ct).ConfigureAwait(false) ?? [];
        var page = targets.OfType<JsonObject>().FirstOrDefault(match)
            ?? throw new InvalidOperationException($"No page on DevTools port {port} {wanted}.");
        var address = (string?)page["webSocketDebuggerUrl"]
            ?? throw new InvalidOperationException($"The page on DevTools port {port} accepts no debugger connection.");

        var connection = new CdpConnection((string?)page["id"] ?? "", (string?)page["url"] ?? "", onEvent);
        try
        {
            await connection.socket.ConnectAsync(new Uri(address), ct).ConfigureAwait(false);
        }
        catch
        {
            connection.Dispose();
            throw;
        }
        _ = Task.Run(connection.ReadAsync, CancellationToken.None);
        return connection;
    }

    /// <summary>
    /// Runs <paramref name="scripts"/>, in order, at the start of every document from now on, in the page
    /// and in every frame below it. Call once.
    /// <para>
    /// Chromium runs a cross-site frame in another process, as a target of its own that the page's session
    /// does not reach. WebView2 covers those itself; here they are attached as they appear, held before
    /// their first script until ours are in, and searched for further frames below them.
    /// </para>
    /// </summary>
    public Task AddDocumentScriptsAsync(IReadOnlyList<string> scripts, CancellationToken ct)
    {
        documentScripts = scripts;
        return PrepareAsync(null, ct);
    }

    private async Task PrepareAsync(string? session, CancellationToken ct)
    {
        await SendAsync("Page.enable", null, session, CallTimeout, ct).ConfigureAwait(false);
        foreach (var script in documentScripts)
            await SendAsync("Page.addScriptToEvaluateOnNewDocument", new() { ["source"] = script }, session, CallTimeout, ct).ConfigureAwait(false);
        await SendAsync("Target.setAutoAttach",
            new() { ["autoAttach"] = true, ["waitForDebuggerOnStart"] = true, ["flatten"] = true }, session, CallTimeout, ct).ConfigureAwait(false);
    }

    private async Task AdoptAsync(string session, bool isFrame)
    {
        try
        {
            if (isFrame) await PrepareAsync(session, stopping.Token).ConfigureAwait(false);
        }
        catch (Exception ex) when (IsConnectionOrCallFailure(ex)) { /* the frame has gone, or refused; let it run unrecorded */ }

        // Always, whatever happened above and whatever it is (workers are attached too): a target left
        // waiting for its debugger never starts.
        try { await SendAsync("Runtime.runIfWaitingForDebugger", null, session, CallTimeout, stopping.Token).ConfigureAwait(false); }
        catch (Exception ex) when (IsConnectionOrCallFailure(ex)) { /* already gone */ }
    }

    private static bool IsConnectionOrCallFailure(Exception ex) =>
        ex is InvalidOperationException or TimeoutException or OperationCanceledException or WebSocketException;

    /// <summary>Calls <paramref name="method"/> on the page and returns its result. Throws
    /// <see cref="TimeoutException"/> when no answer comes in time and
    /// <see cref="InvalidOperationException"/> when the page refuses it or has closed.</summary>
    public Task<JsonObject> SendAsync(string method, JsonObject? args, CancellationToken ct, TimeSpan? timeout = null) =>
        SendAsync(method, args, null, timeout ?? CallTimeout, ct);

    private async Task<JsonObject> SendAsync(string method, JsonObject? args, string? session, TimeSpan timeout, CancellationToken ct)
    {
        var id = Interlocked.Increment(ref lastId);
        var answer = new TaskCompletionSource<JsonObject>(TaskCreationOptions.RunContinuationsAsynchronously);
        pending[id] = answer;
        try
        {
            if (completion.Task.IsCompleted) throw new InvalidOperationException("The DevTools connection has closed.");
            var message = new JsonObject { ["id"] = id, ["method"] = method, ["params"] = args ?? [] };
            if (session != null) message["sessionId"] = session;
            await sending.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                await socket.SendAsync(JsonSerializer.SerializeToUtf8Bytes(message), WebSocketMessageType.Text, true, ct).ConfigureAwait(false);
            }
            finally { sending.Release(); }

            JsonObject reply;
            try { reply = await answer.Task.WaitAsync(timeout, ct).ConfigureAwait(false); }
            catch (TimeoutException) { throw new TimeoutException($"{method} did not respond within {timeout.TotalSeconds:0}s — the page may be showing a blocking dialog or is otherwise unresponsive."); }
            if (reply["error"] is JsonObject error) throw new InvalidOperationException($"DevTools refused {method}: {(string?)error["message"]}");
            return reply["result"] as JsonObject ?? [];
        }
        finally { pending.TryRemove(id, out _); }
    }

    private async Task ReadAsync()
    {
        var buffer = new byte[64 * 1024];
        using var message = new MemoryStream();
        try
        {
            while (true)
            {
                var part = await socket.ReceiveAsync(buffer, stopping.Token).ConfigureAwait(false);
                if (part.MessageType == WebSocketMessageType.Close) break;
                message.Write(buffer, 0, part.Count);
                if (!part.EndOfMessage) continue;
                var node = JsonNode.Parse(message.GetBuffer().AsSpan(0, (int)message.Length)) as JsonObject;
                message.SetLength(0);
                if (node != null) Dispatch(node);
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or WebSocketException or ObjectDisposedException) { /* closed */ }
        finally
        {
            completion.TrySetResult();
            foreach (var call in pending.Values)
                call.TrySetException(new InvalidOperationException("The DevTools connection has closed."));
        }
    }

    // Runs on the read loop, so it must not wait for an answer: the loop is what would deliver it.
    private void Dispatch(JsonObject message)
    {
        if (message["id"] is JsonNode id)
        {
            if (pending.TryGetValue(id.GetValue<int>(), out var call)) call.TrySetResult(message);
            return;
        }

        if (message["params"] is not JsonObject args || (string?)message["method"] is not string method) return;
        if (method == "Target.attachedToTarget" && (string?)args["sessionId"] is string session)
        {
            _ = AdoptAsync(session, (string?)args["targetInfo"]?["type"] == "iframe");
            return;
        }
        if (message["sessionId"] is not null) return;
        // A listener failing must not end the connection.
        try { onEvent(method, args); }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"AutoWebNav DevTools listener failed: {ex}"); }
    }

    /// <summary>Disconnects. The page itself is left alone.</summary>
    public void Dispose()
    {
        completion.TrySetResult();
        stopping.Cancel();
        socket.Dispose();
    }
}
