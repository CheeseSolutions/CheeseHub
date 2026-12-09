using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;

namespace CheeseSolutions.Avalonia.Tests;

/// <summary>From CheeseGit's tests, plus <see cref="WindowPlacement.Track"/>.</summary>
public sealed class WindowPlacementTests
{
    private static readonly List<(PixelRect, double)> TwoScreens =
    [
        (new PixelRect(0, 0, 2560, 1400), 1.0),
        (new PixelRect(2560, 0, 3840, 2100), 2.0),
    ];

    [Fact]
    public void Position_on_a_screen_is_kept()
    {
        var (size, position) = WindowPlacement.Fit(new WindowPlacement { Width = 1400, Height = 900, X = 3000, Y = 200 }, TwoScreens);
        Assert.Equal(new PixelPoint(3000, 200), position);
        Assert.Equal(new Size(1400, 900), size);
    }

    [Fact]
    public void Position_on_an_unplugged_screen_is_dropped()
    {
        var (_, position) = WindowPlacement.Fit(new WindowPlacement { Width = 1400, Height = 900, X = 7000, Y = 200 }, TwoScreens);
        Assert.Null(position);
    }

    [Fact]
    public void Title_bar_above_the_screen_is_dropped()
    {
        var (_, position) = WindowPlacement.Fit(new WindowPlacement { Width = 1400, Height = 900, X = 100, Y = -500 }, TwoScreens);
        Assert.Null(position);
    }

    [Fact]
    public void Size_shrinks_to_the_screen()
    {
        // The second screen is 1920x1050 DIPs at 200%.
        var (size, _) = WindowPlacement.Fit(new WindowPlacement { Width = 2400, Height = 1300, X = 2600, Y = 0 }, TwoScreens);
        Assert.Equal(new Size(1920, 1050), size);
    }

    [Fact]
    public void Unknown_position_keeps_the_size()
    {
        var (size, position) = WindowPlacement.Fit(new WindowPlacement { Width = 1000, Height = 700 }, TwoScreens);
        Assert.Null(position);
        Assert.Equal(new Size(1000, 700), size);
    }

    [AvaloniaFact]
    public void Track_restores_the_size_and_reports_the_normal_bounds_on_close()
    {
        WindowPlacement? saved = null;
        var window = new Window { Width = 800, Height = 600, MinWidth = 500, MinHeight = 300 };
        WindowPlacement.Track(window, new WindowPlacement { Width = 1000, Height = 200, Maximized = true }, p => saved = p);
        Assert.Equal(1000, window.Width);
        Assert.Equal(300, window.Height); // the minimum wins over a smaller saved height
        Assert.Equal(WindowState.Maximized, window.WindowState);
        window.Show();
        window.Close();
        Assert.NotNull(saved);
        Assert.Equal(1000, saved.Width);
        Assert.Equal(300, saved.Height);
        Assert.True(saved.Maximized);
    }

    [AvaloniaFact]
    public void Track_without_a_saved_placement_keeps_the_window_default()
    {
        WindowPlacement? saved = null;
        var window = new Window { Width = 800, Height = 600 };
        WindowPlacement.Track(window, null, p => saved = p);
        window.Show();
        window.Close();
        Assert.Equal(new Size(800, 600), new Size(saved!.Width, saved.Height));
        Assert.False(saved.Maximized);
    }
}
