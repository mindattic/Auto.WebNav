using System.Text.Json.Nodes;

namespace AutoWebNav.WebView2;

/// <summary>
/// One <see cref="SessionRecording"/> attached to a page over its DevTools port instead of through
/// WebView2 (<see cref="SessionRecording.AttachCdpAsync"/>). It lasts as long as the page: a reload or a
/// navigation keeps it, closing the page ends it and completes <see cref="Completion"/>, and a host that
/// reopens the page attaches again.
/// </summary>
public sealed class CdpAttachment : IDisposable
{
    /// <summary>What frames.js looks for in the top document when there is no WebView2 to post to.</summary>
    private const string HostBinding = "__awnHostPost";

    private readonly CdpConnection connection;

    private CdpAttachment(CdpConnection connection) => this.connection = connection;

    /// <inheritdoc cref="CdpConnection.TargetUrl"/>
    public string TargetUrl => connection.TargetUrl;

    /// <inheritdoc cref="CdpConnection.Completion"/>
    public Task Completion => connection.Completion;

    /// <param name="port">A DevTools port on 127.0.0.1.</param>
    /// <param name="urlContains">Picks the page.</param>
    /// <param name="documentScripts">Run, in order, at the start of every document from now on, frames included.</param>
    /// <param name="currentDocumentScript">Run once in the document already loaded.</param>
    /// <param name="onMessage">A page's message to the host, as JSON.</param>
    /// <param name="onNavigated">The top document's new URL.</param>
    /// <param name="ct">Cancels attaching, not the attachment.</param>
    internal static async Task<CdpAttachment> AttachAsync(
        int port, string urlContains, IReadOnlyList<string> documentScripts, string currentDocumentScript,
        Action<string> onMessage, Action<string> onNavigated, CancellationToken ct)
    {
        var connection = await CdpConnection.ToPageAsync(port, urlContains, (method, args) =>
        {
            if (method == "Runtime.bindingCalled" && (string?)args["name"] == HostBinding && (string?)args["payload"] is string payload)
                onMessage(payload);
            else if (method == "Page.frameNavigated" && args["frame"] is JsonObject frame && frame["parentId"] is null)
                onNavigated((string?)frame["url"] + (string?)frame["urlFragment"]);
        }, ct).ConfigureAwait(false);
        try
        {
            await connection.SendAsync("Runtime.enable", null, ct).ConfigureAwait(false);
            await connection.SendAsync("Runtime.addBinding", new() { ["name"] = HostBinding }, ct).ConfigureAwait(false);
            await connection.AddDocumentScriptsAsync(documentScripts, ct).ConfigureAwait(false);
            await connection.SendAsync("Runtime.evaluate", new() { ["expression"] = currentDocumentScript }, ct).ConfigureAwait(false);
            return new CdpAttachment(connection);
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    /// <summary>Stops recording this page. The page itself is left alone.</summary>
    public void Dispose() => connection.Dispose();
}
