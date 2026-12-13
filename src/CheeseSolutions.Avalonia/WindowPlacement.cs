using Avalonia;
using Avalonia.Controls;

namespace CheeseSolutions.Avalonia;

/// <summary>
/// A window's last normal (not maximized) bounds, for the app to keep in its settings (ADR 0018, from CheeseGit). Size in
/// DIPs, position in screen pixels. <see cref="Track"/> restores a window from it and reports the new value on close.
/// </summary>
public sealed class WindowPlacement
{
    public double Width { get; set; }

    public double Height { get; set; }

    /// <summary>Unset where the platform does not report positions (Wayland).</summary>
    public int? X { get; set; }

    public int? Y { get; set; }

    public bool Maximized { get; set; }

    /// <summary>
    /// Restores <paramref name="window"/> from <paramref name="saved"/> (call it before the window is shown, e.g. in its
    /// constructor) and calls <paramref name="save"/> with its placement once it has closed. The window's own size is the
    /// default and its MinWidth/MinHeight the floor.
    /// </summary>
    /// <remarks>
    /// <paramref name="save"/> runs from the window's <c>Closed</c> event, after any <c>Closed</c> handler subscribed
    /// earlier. Call <see cref="Track"/> before subscribing a handler that shuts the app down or disposes the store
    /// <paramref name="save"/> writes to, or the save runs against a disposed store (CheeseFM 0.5.0 crashed that way).
    /// </remarks>
    public static void Track(Window window, WindowPlacement? saved, Action<WindowPlacement> save)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(save);
        // Last normal bounds: maximizing reports the screen's size, which must not become the restored size.
        var normalSize = new Size(window.Width, window.Height);
        PixelPoint? normalPosition = null;
        if (saved is { Width: > 0, Height: > 0 })
        {
            var screens = window.Screens.All.Select(s => (s.WorkingArea, s.Scaling)).ToList();
            var (size, position) = Fit(saved, screens);
            window.Width = Math.Max(size.Width, window.MinWidth);
            window.Height = Math.Max(size.Height, window.MinHeight);
            normalSize = new Size(window.Width, window.Height);
            if (position is { } p)
            {
                window.WindowStartupLocation = WindowStartupLocation.Manual;
                window.Position = p;
                normalPosition = p;
            }
            else
            {
                window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }
            if (saved.Maximized) window.WindowState = WindowState.Maximized;
        }
        window.Resized += (_, e) =>
        {
            if (window.WindowState == WindowState.Normal) normalSize = e.ClientSize;
        };
        window.PositionChanged += (_, e) =>
        {
            if (window.WindowState == WindowState.Normal) normalPosition = e.Point;
        };
        window.Closed += (_, _) =>
        {
            // Wayland does not tell clients where their windows are: Position stays (0, 0) there.
            var knowsPosition = normalPosition is { } p && p != default;
            save(new WindowPlacement
            {
                Width = normalSize.Width,
                Height = normalSize.Height,
                X = knowsPosition ? normalPosition!.Value.X : null,
                Y = knowsPosition ? normalPosition!.Value.Y : null,
                Maximized = window.WindowState == WindowState.Maximized,
            });
        };
    }

    /// <summary>
    /// Where a saved window may reopen: the screen that holds its title bar, with the size shrunk to that
    /// screen's working area. A position whose title bar is on no screen (a monitor was unplugged) gives
    /// no position, so the window is centred instead of opening where it cannot be grabbed.
    /// </summary>
    public static (Size Size, PixelPoint? Position) Fit(WindowPlacement saved, IReadOnlyList<(PixelRect WorkingArea, double Scaling)> screens)
    {
        ArgumentNullException.ThrowIfNull(saved);
        ArgumentNullException.ThrowIfNull(screens);
        var size = new Size(saved.Width, saved.Height);
        if (saved.X is not { } x || saved.Y is not { } y) return (FitTo(size, Primary(screens)), null);

        foreach (var screen in screens)
        {
            var titleBar = new PixelRect(x, y, Math.Max(1, (int)(size.Width * screen.Scaling)), (int)(32 * screen.Scaling));
            var visible = titleBar.Intersect(screen.WorkingArea);
            if (visible.Width < 120 * screen.Scaling || visible.Height < 16 * screen.Scaling) continue;
            return (FitTo(size, screen), new PixelPoint(x, y));
        }
        return (FitTo(size, Primary(screens)), null);
    }

    private static (PixelRect WorkingArea, double Scaling)? Primary(IReadOnlyList<(PixelRect WorkingArea, double Scaling)> screens) =>
        screens.Count > 0 ? screens[0] : null;

    private static Size FitTo(Size size, (PixelRect WorkingArea, double Scaling)? screen)
    {
        if (screen is not { } s || s.WorkingArea.Width <= 0) return size;
        return new Size(Math.Min(size.Width, s.WorkingArea.Width / s.Scaling), Math.Min(size.Height, s.WorkingArea.Height / s.Scaling));
    }
}
