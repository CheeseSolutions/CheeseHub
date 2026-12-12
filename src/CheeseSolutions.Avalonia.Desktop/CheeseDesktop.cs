using Avalonia;

namespace CheeseSolutions.Avalonia.Desktop;

/// <summary>The desktop start of a suite app (P8).</summary>
public static class CheeseDesktop
{
    /// <summary>
    /// Names every window after <paramref name="appId"/> (the SDK's <c>CheeseApp.Id</c>): the X11 WM_CLASS and the Wayland
    /// app id, which default to the assembly name. Launchers match windows to the desktop file (named after the app id)
    /// by them and show its icon. Call it after <c>UsePlatformDetect</c>.
    /// </summary>
    /// <param name="nativeWayland">Native Wayland when a compositor is running, else X11 (XWayland). Off: X11 only.</param>
    /// <param name="overlayPopups">Popups (menus, flyouts) in the window's overlay layer instead of their own windows,
    /// so a capture of the window's visual tree includes them (snapshot runs).</param>
    public static AppBuilder UseCheeseDesktop(this AppBuilder builder, string appId, bool nativeWayland = false, bool overlayPopups = false)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrEmpty(appId);
        builder = builder
            .With(new X11PlatformOptions { WmClass = appId, OverlayPopups = overlayPopups })
            .With(new WaylandPlatformOptions { AppId = appId });
        return nativeWayland ? builder.UseWaylandWithFallback() : builder;
    }
}
