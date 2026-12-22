using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AutoWebNav.WebView2;

/// <summary>
/// One <see cref="SessionRecording"/> attached to a page over its DevTools port instead of through
/// WebView2 (<see cref="SessionRecording.AttachCdpAsync"/>). It lasts as long as the page's target: a
/// reload or a navigation keeps it, closing the page ends it and completes <see cref="Completion"/>, and
/// a host that reopens the page attaches again.
/// </summary>
public sealed class CdpAttachment : IDisposable
{
    /// <summary>What frames.js looks for in the top document when there is no WebView2 to post to.</summary>
    private const string HostBinding = "__awnHostPost";

    private static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(30);

    private readonly ClientWebSocket socket = new();
    private readonly ConcurrentDictionary<int, TaskCompletionSource<JsonObject>> pending = new();
    private readonly SemaphoreSlim sending = new(1, 1);
    private readonly CancellationTokenSource stopping = new();
    private readonly TaskCompletionSource completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly IReadOnlyList<string> documentScripts;
    private readonly Action<string> onMessage;
    private readonly Action<string> onNavigated;
    private int lastId;

    private CdpAttachment(string targetUrl, IReadOnlyList<string> documentScripts, Action<string> onMessage, Action<string> onNavigated)
    {
        TargetUrl = targetUrl;
        this.documentScripts = documentScripts;
        this.onMessage = onMessage;
        this.onNavigated = onNavigated;
    }

    /// <summary>The page's URL when it was attached.</summary>
    public string TargetUrl { get; }

    /// <summary>Completes when the page has closed, the browser has gone, or this was disposed. Never faults.</summary>
    public Task Completion => completion.Task;

    /// <param name="port">A DevTools port on 127.0.0.1.</param>
    /// <param name="urlContains">Picks the page target.</param>
    /// <param name="documentScripts">Run, in order, at the start of every document from now on, frames included.</param>
    /// <param name="currentDocumentScript">Run once in the document already loaded.</param>
    /// <param name="onMessage">A page's message to the host, as JSON.</param>
    /// <param name="onNavigated">The top document's new URL.</param>
    /// <param name="ct">Cancels attaching, not the attachment.</param>
    internal static async Task<CdpAttachment> AttachAsync(
        int port, string urlContains, IReadOnlyList<string> documentScripts, string currentDocumentScript,
        Action<string> onMessage, Action<string> onNavigated, CancellationToken ct)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        var targets = await http.GetFromJsonAsync<JsonArray>($"http://127.0.0.1:{port}/json/list", ct).ConfigureAwait(false) ?? [];
        var page = targets.OfType<JsonObject>().FirstOrDefault(t =>
                (string?)t["type"] == "page" &&
                ((string?)t["url"] ?? "").Contains(urlContains, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"No page on DevTools port {port} has a URL containing \"{urlContains}\".");
        var address = (string?)page["webSocketDebuggerUrl"]
            ?? throw new InvalidOperationException($"The page on DevTools port {port} accepts no debugger connection.");

        var attachment = new CdpAttachment((string?)page["url"] ?? "", documentScripts, onMessage, onNavigated);
        try
        {
            await attachment.socket.ConnectAsync(new Uri(address), ct).ConfigureAwait(false);
            _ = Task.Run(attachment.ReadAsync, CancellationToken.None);

            await attachment.SendAsync("Runtime.enable", null, null, ct).ConfigureAwait(false);
            await attachment.SendAsync("Runtime.addBinding", new() { ["name"] = HostBinding }, null, ct).ConfigureAwait(false);
            await attachment.PrepareAsync(null, ct).ConfigureAwait(false);
            await attachment.SendAsync("Runtime.evaluate", new() { ["expression"] = currentDocumentScript }, null, ct).ConfigureAwait(false);
            return attachment;
        }
        catch
        {
            attachment.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Installs the document scripts in one session: the page's own (null), or that of a cross-site
    /// frame. Chromium runs such a frame in another process as a target of its own, which the page's
    /// session does not reach. WebView2 covers those itself; here they are attached as they appear,
    /// held before their first script until ours are in, and searched for further frames below them.
    /// </summary>
    private async Task PrepareAsync(string? session, CancellationToken ct)
    {
        await SendAsync("Page.enable", null, session, ct).ConfigureAwait(false);
        foreach (var script in documentScripts)
            await SendAsync("Page.addScriptToEvaluateOnNewDocument", new() { ["source"] = script }, session, ct).ConfigureAwait(false);
        await SendAsync("Target.setAutoAttach",
            new() { ["autoAttach"] = true, ["waitForDebuggerOnStart"] = true, ["flatten"] = true }, session, ct).ConfigureAwait(false);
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
        try { await SendAsync("Runtime.runIfWaitingForDebugger", null, session, stopping.Token).ConfigureAwait(false); }
        catch (Exception ex) when (IsConnectionOrCallFailure(ex)) { /* already gone */ }
    }

    private static bool IsConnectionOrCallFailure(Exception ex) =>
        ex is InvalidOperationException or TimeoutException or OperationCanceledException or WebSocketException;

    private async Task<JsonObject> SendAsync(string method, JsonObject? args, string? session, CancellationToken ct)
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
            try { reply = await answer.Task.WaitAsync(CallTimeout, ct).ConfigureAwait(false); }
            catch (TimeoutException) { throw new TimeoutException($"DevTools did not answer {method} within {CallTimeout.TotalSeconds:0} s."); }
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

        if (message["params"] is not JsonObject args) return;
        // A frame's own session needs no listening to: what happens in there reaches the top document
        // over frames.js, and only the top document's navigations are recorded.
        var isPage = message["sessionId"] is null;
        switch ((string?)message["method"])
        {
            case "Runtime.bindingCalled":
                if (isPage && (string?)args["name"] == HostBinding) Tell(onMessage, (string?)args["payload"]);
                break;
            case "Page.frameNavigated":
                if (isPage && args["frame"] is JsonObject frame && frame["parentId"] is null)
                    Tell(onNavigated, (string?)frame["url"] + (string?)frame["urlFragment"]);
                break;
            case "Target.attachedToTarget":
                if ((string?)args["sessionId"] is string session)
                    _ = AdoptAsync(session, (string?)args["targetInfo"]?["type"] == "iframe");
                break;
        }
    }

    // A host's own event handler failing must not end the recording.
    private static void Tell(Action<string> listener, string? text)
    {
        if (text is null) return;
        try { listener(text); }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"AutoWebNav recording listener failed: {ex}"); }
    }

    /// <summary>Stops recording this page. The page itself is left alone.</summary>
    public void Dispose()
    {
        completion.TrySetResult();
        stopping.Cancel();
        socket.Dispose();
    }
}
