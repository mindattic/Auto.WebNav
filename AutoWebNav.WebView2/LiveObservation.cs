using Microsoft.Web.WebView2.Core;

namespace AutoWebNav.WebView2;

/// <summary>
/// Live Observation for one running host app: every WebView2 browser process it creates opens a
/// local Chrome DevTools Protocol port, and the app registers itself (name, PID, one port per pane)
/// in a shared discovery folder. An external observer — <c>tools/awn-observe.mjs</c> in the
/// AutoWebNav repo, Playwright's <c>connectOverCDP</c>, anything that speaks CDP — can then find
/// and attach to the ALREADY-RUNNING app, read its live DOM, screenshot it and follow what it does,
/// without a relaunch or special command-line flags.
/// <para>
/// Built once here and adopted the same way by every AutoWebNav host (JobHunt, Automata,
/// KdpPublish), per the house rule that an AutoWebNav-level capability is never bolted onto a
/// single app. The ports are unauthenticated and bound to 127.0.0.1 only, open for as long as the
/// app runs.
/// </para>
/// <para>
/// Usage, once per app:
/// <code>
/// observation = new LiveObservation("KdpPublish");
/// Title = observation.WindowTitle;
/// var env = await CoreWebView2Environment.CreateAsync(userDataFolder: folder,
///     options: observation.OptionsFor("board", preferredPort: 9369));
/// // ... and observation.Dispose() when the window closes.
/// </code>
/// The registration itself is <see cref="InstanceRegistry"/>, which has no WebView2 in it: an app whose
/// pages are hosted by something else (Electron) uses that directly.
/// </para>
/// <para>
/// A page in a registered pane may also define <c>window.__awnObserve = () =&gt; ({ running,
/// summary, log })</c>; the observer reports that instead of a generic page summary, which is how
/// a host's own control panel tells an observer what the app is doing right now.
/// </para>
/// </summary>
public sealed class LiveObservation(string app) : ILaneObserver, IDisposable
{
    private readonly InstanceRegistry registry = new(app);

    /// <inheritdoc cref="InstanceRegistry.RegistryDirectory"/>
    public static string RegistryDirectory => InstanceRegistry.RegistryDirectory;

    /// <inheritdoc cref="InstanceRegistry.App"/>
    public string App => registry.App;

    /// <inheritdoc cref="InstanceRegistry.ProcessId"/>
    public int ProcessId => registry.ProcessId;

    /// <inheritdoc cref="InstanceRegistry.RegistryFile"/>
    public string RegistryFile => registry.RegistryFile;

    /// <inheritdoc cref="InstanceRegistry.WindowTitle"/>
    public string WindowTitle => registry.WindowTitle;

    /// <inheritdoc cref="InstanceRegistry.Panes"/>
    public IReadOnlyDictionary<string, int> Panes => registry.Panes;

    /// <summary>
    /// Environment options for one pane's WebView2 browser process, with a CDP port added and the
    /// pane registered. The port is <paramref name="preferredPort"/> unless the environment
    /// variable <c>AWN_&lt;APP&gt;_&lt;PANE&gt;_CDP_PORT</c> overrides it (or, for compatibility,
    /// <paramref name="legacyPortEnvVar"/>), and falls back to a free OS-assigned port when that
    /// one is already taken — the registry always records the port actually used, so an observer
    /// never has to guess. Omit <paramref name="preferredPort"/> (or pass 0) for a pane with no
    /// fixed convention — e.g. one of several short-lived off-screen lanes — to take any free port
    /// directly. <paramref name="baseOptions"/>' other browser arguments are kept.
    /// </summary>
    public CoreWebView2EnvironmentOptions OptionsFor(
        string pane, int preferredPort = 0, CoreWebView2EnvironmentOptions? baseOptions = null, string? legacyPortEnvVar = null)
    {
        var port = registry.RegisterFreePort(pane, preferredPort, legacyPortEnvVar);
        var options = baseOptions ?? new CoreWebView2EnvironmentOptions();
        var arg = $"--remote-debugging-port={port}";
        options.AdditionalBrowserArguments = string.IsNullOrWhiteSpace(options.AdditionalBrowserArguments)
            ? arg
            : $"{options.AdditionalBrowserArguments} {arg}";
        return options;
    }

    /// <inheritdoc cref="InstanceRegistry.Unregister"/>
    public void Unregister(string pane) => registry.Unregister(pane);

    /// <summary>An off-screen lane is a pane with no preferred port.</summary>
    CoreWebView2EnvironmentOptions? ILaneObserver.LaneOpening(string lane) => OptionsFor(lane);

    void ILaneObserver.LaneClosed(string lane) => Unregister(lane);

    /// <inheritdoc cref="InstanceRegistry.Dispose"/>
    public void Dispose() => registry.Dispose();
}
