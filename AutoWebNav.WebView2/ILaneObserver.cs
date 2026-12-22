using Microsoft.Web.WebView2.Core;

namespace AutoWebNav.WebView2;

/// <summary>
/// What <see cref="OffscreenWebView2Factory"/> tells an observer about each lane it hosts: that the
/// lane is about to open, which is the observer's one chance to add browser arguments, and that it has
/// closed. The factory knows nothing else about being observed. <see cref="LiveObservation"/> is the
/// implementation every host app passes; it gives the lane a CDP port and lists it as a pane.
/// </summary>
public interface ILaneObserver
{
    /// <summary>Called before a lane's browser process starts. Returns the environment options to
    /// start it with, or null for WebView2's defaults.</summary>
    CoreWebView2EnvironmentOptions? LaneOpening(string lane);

    /// <summary>Called when a lane has been disposed. Must not throw.</summary>
    void LaneClosed(string lane);
}
