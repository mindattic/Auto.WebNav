using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using AutoWebNav;

namespace AutoWebNav.WebView2;

/// <summary>
/// Attaches a file to a page's <c>&lt;input type="file"&gt;</c> element via Chrome DevTools
/// Protocol's <c>DOM.setFileInputFiles</c> — no native OS file-picker dialog ever opens. Ported
/// from Prose.KdpPublish.
/// <para>
/// It takes a JavaScript EXPRESSION rather than a selector, and that difference is the whole reason
/// an upload can now reach where every other action already could. <c>DOM.setFileInputFiles</c>
/// needs a RemoteObject, which means something has to be evaluated to produce the element — and a
/// <c>document.querySelector</c> stops at a shadow boundary, so the one action that did not go
/// through the resolver was the one action that stopped at the first component library it met.
/// Handed <c>window.__automataLastResolved</c> instead, it gets whatever the resolver found: inside
/// an open shadow root, inside a closed one, inside a same-origin frame.
/// </para>
/// <para>
/// A CROSS-ORIGIN frame is still out of reach here, and for a reason nothing in this file can fix:
/// the expression is evaluated in the top document's context, and the element is not in it. Reaching
/// that one means a per-frame execution context, which is a different mechanism again — the caller
/// checks for it and says so rather than attaching the wrong file to the wrong input.
/// </para>
/// </summary>
public static class DomFileInjector
{
    /// <summary>Sets the file of the first element matching the CSS <paramref name="selector"/> —
    /// for callers that address inputs by selector rather than through the resolver.</summary>
    public static Task InjectBySelectorAsync(
        CoreWebView2 core, string filePath, string selector = "input[type=file]", CancellationToken ct = default)
        => InjectAsync(core, filePath, $"document.querySelector({JsonSerializer.Serialize(selector)})", ct);

    /// <summary>Evaluates <paramref name="expression"/> to an element and sets its file to
    /// <paramref name="filePath"/>. Throws if the expression yields no element after retrying.</summary>
    public static async Task InjectAsync(
        CoreWebView2 core, string filePath, string expression = "document.querySelector('input[type=file]')",
        CancellationToken ct = default)
    {
        var evalParams = JsonSerializer.Serialize(new { expression });

        // A client-rendered SPA's file inputs may not be in the DOM immediately after
        // navigation — retry across a real render window before concluding the control
        // genuinely doesn't exist.
        JsonElement result = default;
        var found = false;
        for (var attempt = 0; attempt < 10 && !found; attempt++)
        {
            if (attempt > 0) await Task.Delay(1000, ct);
            var evalResultJson = await WithTimeout(
                core.CallDevToolsProtocolMethodAsync("Runtime.evaluate", evalParams), "CallDevToolsProtocolMethodAsync(Runtime.evaluate)", ct);
            using var doc = JsonDocument.Parse(evalResultJson);
            found = doc.RootElement.TryGetProperty("result", out result) &&
                    result.TryGetProperty("objectId", out _);
            if (found) result = result.Clone();
        }

        if (!found || !result.TryGetProperty("objectId", out var objectIdProp))
        {
            throw new InvalidOperationException(
                $"'{expression}' yielded no element on the current page after retrying for 10 seconds.");
        }

        var objectId = objectIdProp.GetString();
        var setFilesParams = JsonSerializer.Serialize(new { files = new[] { filePath }, objectId });
        await WithTimeout(
            core.CallDevToolsProtocolMethodAsync("DOM.setFileInputFiles", setFilesParams), "CallDevToolsProtocolMethodAsync(DOM.setFileInputFiles)", ct);
    }

    // CallDevToolsProtocolMethodAsync takes no CancellationToken and has no built-in timeout —
    // same hard backstop as WebView2BrowserSurface.WithTimeout, so a blocked renderer can't hang
    // an upload forever (AWN2-T52, against the hard-timeout guarantee AWN2-T19 closed).
    private static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(30);

    private static async Task<string> WithTimeout(Task<string> task, string what, CancellationToken ct)
    {
        var winner = await Task.WhenAny(task, Task.Delay(CallTimeout, ct));
        if (winner != task)
        {
            // A fired cancellation token also makes the delay win — surface the cancel as a
            // cancel, not as a fake "page is unresponsive" timeout.
            ct.ThrowIfCancellationRequested();
            throw new TimeoutException($"{what} did not respond within {CallTimeout.TotalSeconds}s — the page may be showing a blocking dialog or is otherwise unresponsive.");
        }
        return await task;
    }
}
