using System.Text.Json;
using System.Text.Json.Nodes;

namespace AutoWebNav;

/// <summary>
/// <see cref="IBrowserSurface"/> over a localhost DevTools port: drives an Electron view, or any other
/// Chromium page, the way <c>AutoWebNav.WebView2.WebView2BrowserSurface</c> drives a WebView2 one. Same
/// timeouts, same trusted input, same dialog-free upload, same results, so automation written against the
/// interface moves between the two unchanged.
/// <para>
/// Disposing disconnects and leaves the page open. When the page closes, <see cref="Completion"/>
/// completes and every call throws <see cref="InvalidOperationException"/>.
/// </para>
/// </summary>
public sealed class CdpBrowserSurface : IBrowserSurface, IDisposable
{
    private static readonly TimeSpan NavigationTimeout = TimeSpan.FromSeconds(60);

    private readonly Func<double, CancellationToken, Task>? setZoom;
    private readonly object gate = new();
    private readonly List<(string Loader, bool Loaded)> documents = [];   // since the last NavigateAsync, in order
    private CdpConnection connection = null!;
    private TaskCompletionSource documentsChanged = NewSignal();
    private Action? unregister;
    private volatile string mainFrame = "";
    private volatile string currentUrl = "";

    private CdpBrowserSurface(Func<double, CancellationToken, Task>? setZoom) => this.setZoom = setZoom;

    /// <summary>Attaches to the page whose DevTools target id is <paramref name="targetId"/>.</summary>
    /// <param name="port">The DevTools port on 127.0.0.1.</param>
    /// <param name="targetId">The page's target id: what <c>/json/list</c> calls <c>id</c>.</param>
    /// <param name="setZoom">Applies the browser's own zoom factor to the page and completes once it has
    /// (Electron: <c>webContents.setZoomFactor</c>). DevTools has no call for it, so whoever owns the view
    /// supplies it; null means this surface cannot zoom.</param>
    /// <param name="installToolkit">Install <see cref="ToolkitScripts.DocumentStartJs"/> in this page and
    /// every document after it. False when something else already does, such as a session recording
    /// attached with its own toolkit.</param>
    /// <param name="observe">Registers <paramref name="port"/> under this pane name for as long as the
    /// surface is attached, so <c>tools/awn-observe.mjs</c> finds it.</param>
    /// <param name="ct">Cancels attaching.</param>
    public static Task<CdpBrowserSurface> ConnectAsync(
        int port, string targetId, Func<double, CancellationToken, Task>? setZoom = null, bool installToolkit = true,
        (InstanceRegistry Registry, string Pane)? observe = null, CancellationToken ct = default) =>
        AttachAsync((onEvent, token) => CdpConnection.ToTargetAsync(port, targetId, onEvent, token), port, setZoom, installToolkit, observe, ct);

    /// <summary>Attaches to the first page whose URL contains <paramref name="urlContains"/>; throws when none does.</summary>
    /// <inheritdoc cref="ConnectAsync"/>
    public static Task<CdpBrowserSurface> ConnectToPageAsync(
        int port, string urlContains, Func<double, CancellationToken, Task>? setZoom = null, bool installToolkit = true,
        (InstanceRegistry Registry, string Pane)? observe = null, CancellationToken ct = default) =>
        AttachAsync((onEvent, token) => CdpConnection.ToPageAsync(port, urlContains, onEvent, token), port, setZoom, installToolkit, observe, ct);

    private static async Task<CdpBrowserSurface> AttachAsync(
        Func<Action<string, JsonObject>, CancellationToken, Task<CdpConnection>> connect, int port,
        Func<double, CancellationToken, Task>? setZoom, bool installToolkit,
        (InstanceRegistry Registry, string Pane)? observe, CancellationToken ct)
    {
        var surface = new CdpBrowserSurface(setZoom);
        surface.connection = await connect(surface.OnEvent, ct).ConfigureAwait(false);
        try
        {
            await surface.connection.AddDocumentScriptsAsync(installToolkit ? [ToolkitScripts.DocumentStartJs] : [], ct).ConfigureAwait(false);
            await surface.connection.SendAsync("Page.setLifecycleEventsEnabled", new() { ["enabled"] = true }, ct).ConfigureAwait(false);
            var tree = await surface.connection.SendAsync("Page.getFrameTree", null, ct).ConfigureAwait(false);
            var frame = tree["frameTree"]?["frame"];
            surface.mainFrame = (string?)frame?["id"] ?? surface.connection.TargetId;
            surface.currentUrl = (string?)frame?["url"] + (string?)frame?["urlFragment"];
            // The page is usually loaded already. Its closed shadow roots are past seeing, but the
            // rest of the toolkit works from here.
            if (installToolkit)
                await surface.EvaluateAsync($"if (!window.__automataFrames) {{\n{ToolkitScripts.DocumentStartJs}\n}}", ct).ConfigureAwait(false);
            if (observe is var (registry, pane))
            {
                registry.Register(pane, port);
                surface.unregister = () => registry.Unregister(pane);
            }
            return surface;
        }
        catch
        {
            surface.connection.Dispose();
            throw;
        }
    }

    /// <inheritdoc cref="CdpConnection.Completion"/>
    public Task Completion => connection.Completion;

    public string CurrentUrl => currentUrl;

    private void OnEvent(string method, JsonObject args)
    {
        switch (method)
        {
            case "Page.frameNavigated":
                if (args["frame"] is not JsonObject frame || frame["parentId"] is not null) return;
                mainFrame = (string?)frame["id"] ?? mainFrame;
                currentUrl = (string?)frame["url"] + (string?)frame["urlFragment"];
                Note((string?)frame["loaderId"], loaded: false);
                break;
            case "Page.navigatedWithinDocument":
                if ((string?)args["frameId"] == mainFrame) currentUrl = (string?)args["url"] ?? currentUrl;
                break;
            case "Page.lifecycleEvent":
                if ((string?)args["name"] == "load" && (string?)args["frameId"] == mainFrame)
                    Note((string?)args["loaderId"], loaded: true);
                break;
        }
    }

    private void Note(string? loader, bool loaded)
    {
        if (loader is null) return;
        TaskCompletionSource changed;
        lock (gate)
        {
            documents.Add((loader, loaded));
            changed = documentsChanged;
            documentsChanged = NewSignal();
        }
        changed.TrySetResult();
    }

    private static TaskCompletionSource NewSignal() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    public async Task NavigateAsync(string url, CancellationToken ct)
    {
        lock (gate) documents.Clear();
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(NavigationTimeout);
        try
        {
            var started = await connection.SendAsync("Page.navigate", new() { ["url"] = url }, deadline.Token, NavigationTimeout).ConfigureAwait(false);
            // A failed navigation is a finished one. One within the same document has no loader, and is
            // finished too.
            if (started["errorText"] is not null || (string?)started["loaderId"] is not string loader) return;

            while (true)
            {
                Task changed;
                lock (gate)
                {
                    if (IsFinished(loader)) return;
                    changed = documentsChanged.Task;
                }
                if (await Task.WhenAny(changed, connection.Completion).WaitAsync(deadline.Token).ConfigureAwait(false) != changed)
                    throw new InvalidOperationException("The page closed while it was navigating.");
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or TimeoutException)
        {
            // Told apart, so a cancelled run never reads as an unresponsive page.
            ct.ThrowIfCancellationRequested();
            throw new TimeoutException($"Navigation to {url} did not complete within {NavigationTimeout.TotalSeconds}s.");
        }
    }

    /// <summary>Whether the navigation <paramref name="loader"/> is over: its document loaded, or it was
    /// replaced by another (a script redirect) before it could. Matched by loader, so an earlier
    /// navigation still in flight cannot answer for this one. Call under the lock.</summary>
    private bool IsFinished(string loader)
    {
        var committed = false;
        foreach (var (id, loaded) in documents)
        {
            if (id == loader && loaded) return true;
            if (id == loader) committed = true;
            else if (committed && !loaded) return true;
        }
        return false;
    }

    /// <summary>As WebView2 answers: a string as itself, and "null" for null, undefined or a script that
    /// threw. Anything else comes back as its JSON.</summary>
    public async Task<string> EvalAsync(string script, CancellationToken ct)
    {
        var answer = await EvaluateAsync(script, ct).ConfigureAwait(false);
        if (answer["exceptionDetails"] is not null || answer["result"]?["value"] is not { } value) return "null";
        return value.GetValueKind() == JsonValueKind.String ? value.GetValue<string>() : value.ToJsonString();
    }

    private Task<JsonObject> EvaluateAsync(string script, CancellationToken ct) =>
        connection.SendAsync("Runtime.evaluate", new() { ["expression"] = script, ["returnByValue"] = true }, ct);

    public async Task InjectFileAsync(string filePath, string elementJs, CancellationToken ct)
    {
        // A client-rendered page's inputs may not exist straight after navigation.
        for (var attempt = 0; attempt < 10; attempt++)
        {
            if (attempt > 0) await Task.Delay(1000, ct).ConfigureAwait(false);
            var answer = await connection.SendAsync("Runtime.evaluate", new() { ["expression"] = elementJs }, ct).ConfigureAwait(false);
            // A script that threw also has an objectId: the error's.
            if (answer["exceptionDetails"] is not null || (string?)answer["result"]?["objectId"] is not string element) continue;
            await connection.SendAsync("DOM.setFileInputFiles",
                new() { ["files"] = new JsonArray(filePath), ["objectId"] = element }, ct).ConfigureAwait(false);
            return;
        }
        throw new InvalidOperationException($"'{elementJs}' yielded no element on the current page after retrying for 10 seconds.");
    }

    public async Task ClickAtPointAsync(double x, double y, CancellationToken ct)
    {
        foreach (var type in new[] { "mousePressed", "mouseReleased" })
            await connection.SendAsync("Input.dispatchMouseEvent",
                new() { ["type"] = type, ["x"] = x, ["y"] = y, ["button"] = "left", ["clickCount"] = 1 }, ct).ConfigureAwait(false);
    }

    public async Task TypeTextAsync(string text, CancellationToken ct)
    {
        foreach (var c in text)
        {
            foreach (var type in new[] { "keyDown", "keyUp" })
                await connection.SendAsync("Input.dispatchKeyEvent",
                    new() { ["type"] = type, ["text"] = c.ToString(), ["unmodifiedText"] = c.ToString() }, ct).ConfigureAwait(false);
            await Task.Delay(40, ct).ConfigureAwait(false);
        }
    }

    public async Task PressEnterAsync(CancellationToken ct)
    {
        foreach (var type in new[] { "keyDown", "keyUp" })
        {
            var key = new JsonObject
            {
                ["type"] = type, ["windowsVirtualKeyCode"] = 13, ["nativeVirtualKeyCode"] = 13, ["key"] = "Enter", ["code"] = "Enter",
            };
            if (type == "keyDown")
            {
                key["text"] = "\r";
                key["unmodifiedText"] = "\r";
            }
            await connection.SendAsync("Input.dispatchKeyEvent", key, ct).ConfigureAwait(false);
        }
    }

    public async Task<double> SetZoomAsync(double factor, CancellationToken ct)
    {
        // 1.0 lets the caller fail with what the page really is, not with what was asked.
        if (setZoom == null) return 1.0;

        await setZoom(1.0, ct).ConfigureAwait(false);
        var native = await ViewportWidthAsync(ct).ConfigureAwait(false);
        if (Math.Abs(factor - 1.0) < 0.001 || native <= 0) return 1.0;

        await setZoom(factor, ct).ConfigureAwait(false);
        // Zooming out fits more CSS pixels across, so the ratio of the two widths is the zoom.
        var applied = await ViewportWidthAsync(ct).ConfigureAwait(false);
        return applied <= 0 ? 1.0 : native / applied;
    }

    private async Task<double> ViewportWidthAsync(CancellationToken ct) =>
        double.TryParse(await EvalAsync("String(window.innerWidth)", ct).ConfigureAwait(false),
            System.Globalization.CultureInfo.InvariantCulture, out var width) ? width : 0;

    /// <summary>Disconnects, and takes the pane out of the registry. The page stays open.</summary>
    public void Dispose()
    {
        connection.Dispose();
        Interlocked.Exchange(ref unregister, null)?.Invoke();
    }
}
