using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;

namespace AutoWebNav;

/// <summary>
/// One running host app's entry in the shared discovery folder: its name, its PID and the localhost
/// DevTools port of each pane. An external observer (<c>tools/awn-observe.mjs</c>) reads these to find
/// and attach to an app that is already running.
/// <para>
/// This half knows nothing about what hosts the pages. A WebView2 app uses
/// <c>AutoWebNav.WebView2.LiveObservation</c>, which also opens the ports; an app whose pages already
/// have one (Electron's <c>--remote-debugging-port</c>) registers it here itself:
/// <code>
/// var registry = new InstanceRegistry("PlayPublish");
/// registry.Register("board", 9373);
/// // ... and registry.Dispose() when the app closes.
/// </code>
/// The port must be bound to 127.0.0.1: it is unauthenticated.
/// </para>
/// </summary>
public sealed class InstanceRegistry : IDisposable
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    private readonly Dictionary<string, int> panes = new(StringComparer.OrdinalIgnoreCase);
    private readonly object gate = new();
    private readonly DateTimeOffset startedUtc = DateTimeOffset.UtcNow;
    private bool disposed;

    /// <summary>The shared discovery folder every AutoWebNav host registers into:
    /// <c>%LocalAppData%\MindAttic\AutoWebNav\instances</c>, one JSON file per running instance.</summary>
    public static string RegistryDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MindAttic", "AutoWebNav", "instances");

    public string App { get; }
    public int ProcessId { get; } = Environment.ProcessId;

    /// <summary>This instance's registry file.</summary>
    public string RegistryFile { get; }

    /// <summary>The house window-title convention: <c>"&lt;App&gt; - PID: &lt;n&gt;"</c>, so the
    /// instance an observer is attached to is identifiable at a glance (and in Task Manager).</summary>
    public string WindowTitle => $"{App} - PID: {ProcessId}";

    /// <summary>The ports registered so far, by pane name.</summary>
    public IReadOnlyDictionary<string, int> Panes
    {
        get { lock (gate) return new Dictionary<string, int>(panes, StringComparer.OrdinalIgnoreCase); }
    }

    public InstanceRegistry(string app)
    {
        if (string.IsNullOrWhiteSpace(app)) throw new ArgumentException("An app name is required.", nameof(app));
        App = app.Trim();
        Directory.CreateDirectory(RegistryDirectory);
        RegistryFile = Path.Combine(RegistryDirectory, $"{Sanitize(App)}-{ProcessId}.json");
        PruneStaleEntries();
        Write();
    }

    /// <summary>Registers a pane on a port something else has already opened. Several panes may share
    /// one port, when their pages are separate targets behind it.</summary>
    public void Register(string pane, int port)
    {
        if (string.IsNullOrWhiteSpace(pane)) throw new ArgumentException("A pane name is required.", nameof(pane));
        if (port is <= 0 or >= 65536) throw new ArgumentOutOfRangeException(nameof(port), port, "Not a TCP port.");
        lock (gate) panes[pane.Trim()] = port;
        Write();
    }

    /// <summary>
    /// Chooses a port for a pane the caller is about to open, registers it, and returns it. The port is
    /// <paramref name="preferredPort"/> unless the environment variable
    /// <c>AWN_&lt;APP&gt;_&lt;PANE&gt;_CDP_PORT</c> overrides it (or, for compatibility,
    /// <paramref name="legacyPortEnvVar"/>), and a free OS-assigned one when that is taken or none was
    /// preferred.
    /// </summary>
    public int RegisterFreePort(string pane, int preferredPort = 0, string? legacyPortEnvVar = null)
    {
        if (string.IsNullOrWhiteSpace(pane)) throw new ArgumentException("A pane name is required.", nameof(pane));
        var port = EnvPort($"AWN_{Sanitize(App).ToUpperInvariant()}_{Sanitize(pane).ToUpperInvariant()}_CDP_PORT")
                   ?? (legacyPortEnvVar is null ? null : EnvPort(legacyPortEnvVar))
                   ?? (preferredPort > 0 ? preferredPort : FreePort());
        if (preferredPort > 0 && !IsPortFree(port)) port = FreePort();
        Register(pane, port);
        return port;
    }

    /// <summary>Removes one pane from the registry, e.g. when a short-lived off-screen lane closes
    /// while the rest of the app (and its other panes) keeps running. Harmless if never registered.</summary>
    public void Unregister(string pane)
    {
        lock (gate)
        {
            if (disposed || !panes.Remove(pane.Trim())) return;
        }
        Write();
    }

    /// <summary>Removes this instance from the registry. Called when the app's window closes; a
    /// crash leaves the file behind, which the next registration (and the observer) prunes by PID.</summary>
    public void Dispose()
    {
        lock (gate)
        {
            if (disposed) return;
            disposed = true;
        }
        try { File.Delete(RegistryFile); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    private void Write()
    {
        Dictionary<string, int> snapshot;
        lock (gate)
        {
            if (disposed) return;
            snapshot = new Dictionary<string, int>(panes, StringComparer.OrdinalIgnoreCase);
        }
        var entry = new
        {
            app = App,
            pid = ProcessId,
            exe = Environment.ProcessPath,
            title = WindowTitle,
            startedUtc,
            panes = snapshot,
        };
        // Write-then-move so an observer never reads a half-written file.
        var temp = RegistryFile + ".tmp";
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(entry, Json));
            File.Move(temp, RegistryFile, overwrite: true);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    /// <summary>Deletes registry files whose process is gone (a crashed instance never ran Dispose).</summary>
    private static void PruneStaleEntries()
    {
        foreach (var file in Directory.EnumerateFiles(RegistryDirectory, "*.json"))
        {
            var name = Path.GetFileNameWithoutExtension(file);
            var dash = name.LastIndexOf('-');
            if (dash < 0 || !int.TryParse(name[(dash + 1)..], out var pid) || IsAlive(pid)) continue;
            try { File.Delete(file); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    private static bool IsAlive(int pid)
    {
        try { using var p = Process.GetProcessById(pid); return !p.HasExited; }
        catch (ArgumentException) { return false; }
        catch (InvalidOperationException) { return false; }
    }

    private static int? EnvPort(string name) =>
        int.TryParse(Environment.GetEnvironmentVariable(name), out var p) && p is > 0 and < 65536 ? p : null;

    private static bool IsPortFree(int port)
    {
        try
        {
            var listener = new TcpListener(IPAddress.Loopback, port);
            listener.Start();
            listener.Stop();
            return true;
        }
        catch (SocketException) { return false; }
    }

    private static int FreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private static string Sanitize(string s) =>
        new(s.Trim().Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());
}
