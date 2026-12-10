using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using CheeseSolutions.Theme;

namespace CheeseSolutions.Avalonia.Tests;

public sealed class WindowChromeTests
{
    private static (Window Window, CaptionButtons Buttons, Panel Root) Show(bool canResize = true)
    {
        var buttons = new CaptionButtons { HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Right, VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Top };
        buttons.IsVisible = true; // hidden on macOS by default; the behaviour is tested everywhere
        var root = new Panel { Children = { buttons } };
        var window = new Window { Width = 600, Height = 400, CanResize = canResize, Content = root };
        window.Show();
        return (window, buttons, root);
    }

    [AvaloniaFact]
    public void Caption_buttons_hide_on_macOS_only() => Assert.Equal(!OperatingSystem.IsMacOS(), new CaptionButtons().IsVisible);

    [AvaloniaFact]
    public void Borderless_keeps_the_native_frame_but_drops_the_title_bar()
    {
        var window = new Window();
        CheeseWindowChrome.MakeBorderless(window);
        Assert.True(window.ExtendClientAreaToDecorationsHint);
        Assert.Equal(OperatingSystem.IsMacOS() ? WindowDecorations.Full : WindowDecorations.BorderOnly, window.WindowDecorations);
    }

    [AvaloniaFact]
    public void Maximize_follows_the_window_state_and_hides_without_resizing()
    {
        var (window, buttons, _) = Show();
        var (_, maximize, _) = buttons.Buttons;
        Assert.Equal("Maximize", ToolTip.GetTip(maximize));
        maximize.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Assert.Equal(WindowState.Maximized, window.WindowState);
        Assert.Equal("Restore", ToolTip.GetTip(maximize));
        maximize.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Assert.Equal(WindowState.Normal, window.WindowState);

        var (_, fixedButtons, _) = Show(canResize: false);
        Assert.False(fixedButtons.Buttons.Maximize.IsVisible);
    }

    [AvaloniaFact]
    public void Minimize_and_close_act_on_the_window()
    {
        var (window, buttons, _) = Show();
        buttons.Buttons.Minimize.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Assert.Equal(WindowState.Minimized, window.WindowState);
        var closed = false;
        window.Closed += (_, _) => closed = true;
        buttons.Buttons.Close.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Assert.True(closed);
    }

    [AvaloniaFact]
    public void Close_turns_danger_on_hover()
    {
        var theme = new CheeseTheme(Application.Current!, SuiteAccent.Rose, CheeseTheme.Dark) { TransitionDuration = TimeSpan.Zero };
        var (window, buttons, _) = Show();
        var close = buttons.Buttons.Close;
        var centre = close.TranslatePoint(new Point(close.Bounds.Width / 2, close.Bounds.Height / 2), window)!.Value;
        window.MouseMove(centre);
        var presenter = close.GetVisualDescendants().OfType<ContentPresenter>().First();
        Assert.Equal(theme.Color(ThemeKeys.Danger), ((ISolidColorBrush)presenter.Background!).Color);
        Assert.Equal(theme.Color(ThemeKeys.Background), ((ISolidColorBrush)close.Foreground!).Color);
    }

    [AvaloniaFact]
    public void Title_bar_double_click_maximizes_and_restores()
    {
        var bar = new Border { Background = Brushes.Transparent, Height = 40, VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Top };
        var window = new Window { Width = 600, Height = 400, Content = bar };
        CheeseWindowChrome.TitleBar(window, bar);
        window.Show();
        var p = new Point(300, 20);
        for (var i = 0; i < 2; i++)
        {
            window.MouseDown(p, MouseButton.Left);
            window.MouseUp(p, MouseButton.Left);
        }
        Assert.Equal(WindowState.Maximized, window.WindowState);
    }

    [AvaloniaFact]
    public void Resize_grips_hide_while_maximized()
    {
        var root = new Panel();
        var window = new Window { Width = 600, Height = 400, Content = root };
        CheeseWindowChrome.ResizeGrips(window, root);
        window.Show();
        Assert.Equal(8, root.Children.Count);
        Assert.All(root.Children, g => Assert.True(g.IsVisible));
        window.WindowState = WindowState.Maximized;
        Assert.All(root.Children, g => Assert.False(g.IsVisible));
    }

    [AvaloniaFact]
    public void Caption_buttons_are_caption_buttons_to_the_system()
    {
        // On Windows this makes the maximize button open snap layouts.
        var (minimize, maximize, close) = new CaptionButtons().Buttons;
        Assert.Equal(WindowDecorationsElementRole.MinimizeButton, WindowDecorationProperties.GetElementRole(minimize));
        Assert.Equal(WindowDecorationsElementRole.MaximizeButton, WindowDecorationProperties.GetElementRole(maximize));
        Assert.Equal(WindowDecorationsElementRole.CloseButton, WindowDecorationProperties.GetElementRole(close));
    }
}
