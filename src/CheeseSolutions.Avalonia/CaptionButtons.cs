using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using Avalonia.Styling;

namespace CheeseSolutions.Avalonia;

/// <summary>
/// Minimize, maximize/restore and close for a window drawn by the app (<see cref="CheeseWindowChrome"/>; ADR 0018, from
/// CheeseFM). Flat buttons in the theme's muted text; hover shows <see cref="ThemeKeys.Hover"/>, and close turns
/// <see cref="ThemeKeys.Danger"/>. Maximize hides when the window cannot resize. On macOS the system's traffic lights do
/// this, so the control hides itself there. On Windows the buttons answer the system's hit test as caption buttons, so
/// hovering maximize opens Windows 11's snap layouts; X11 and Wayland ignore those roles.
/// </summary>
public sealed class CaptionButtons : StackPanel
{
    // The glyphs: 10 px marks drawn at the 24 px grid's own scale, so all three are the same size.
    private const string MinimizeGlyph = "M7 12h10";
    private const string MaximizeGlyph = "M7 7h10v10H7z";
    private const string RestoreGlyph = "M7 9h8v8H7zM9 9V7h8v8h-2";
    private const string CloseGlyph = "M7.5 7.5l9 9M16.5 7.5l-9 9";

    private readonly Button _minimize, _maximize, _close;
    private readonly Icon _maximizeIcon;
    private Window? _window;

    public CaptionButtons()
    {
        Orientation = Orientation.Horizontal;
        Spacing = 2;
        VerticalAlignment = VerticalAlignment.Center;
        IsVisible = !OperatingSystem.IsMacOS();
        _maximizeIcon = Glyph(MaximizeGlyph);
        _minimize = Caption(Glyph(MinimizeGlyph), "Minimize");
        _maximize = Caption(_maximizeIcon, "Maximize");
        _close = Caption(Glyph(CloseGlyph), "Close");
        _close.Classes.Add("close");
        // Windows hit-tests these as HTMINBUTTON / HTMAXBUTTON / HTCLOSE (snap layouts on maximize); Avalonia hands the
        // clicks back to the buttons, so Click stays the only action.
        WindowDecorationProperties.SetElementRole(_minimize, WindowDecorationsElementRole.MinimizeButton);
        WindowDecorationProperties.SetElementRole(_maximize, WindowDecorationsElementRole.MaximizeButton);
        WindowDecorationProperties.SetElementRole(_close, WindowDecorationsElementRole.CloseButton);
        _minimize.Click += (_, _) => { if (_window is { } w) w.WindowState = WindowState.Minimized; };
        _maximize.Click += (_, _) => { if (_window is { } w) CheeseWindowChrome.ToggleMaximized(w); };
        _close.Click += (_, _) => _window?.Close();
        Children.AddRange([_minimize, _maximize, _close]);

        static Style On(Func<Selector?, Selector> selector, params Setter[] setters)
        {
            var style = new Style(selector);
            foreach (var setter in setters) style.Setters.Add(setter);
            return style;
        }
        static Setter Use(AvaloniaProperty property, string key) => new(property, new DynamicResourceExtension(key));
        static Selector CaptionButton(Selector? x) => x.OfType<Button>().Class("caption");
        Styles.AddRange(
        [
            On(x => CaptionButton(x), Use(TemplatedControl.ForegroundProperty, ThemeKeys.TextMuted),
                new Setter(TemplatedControl.BackgroundProperty, Brushes.Transparent)),
            On(x => CaptionButton(x).Class(":pointerover"), Use(TemplatedControl.ForegroundProperty, ThemeKeys.Text)),
            On(x => CaptionButton(x).Class(":pointerover").Template().OfType<ContentPresenter>(),
                Use(ContentPresenter.BackgroundProperty, ThemeKeys.Hover), Use(ContentPresenter.ForegroundProperty, ThemeKeys.Text)),
            On(x => CaptionButton(x).Class("close").Class(":pointerover"), Use(TemplatedControl.ForegroundProperty, ThemeKeys.Background)),
            On(x => CaptionButton(x).Class("close").Class(":pointerover").Template().OfType<ContentPresenter>(),
                Use(ContentPresenter.BackgroundProperty, ThemeKeys.Danger), Use(ContentPresenter.ForegroundProperty, ThemeKeys.Background)),
        ]);
    }

    private static Icon Glyph(string data) => new()
    {
        Data = Geometry.Parse(data),
        Width = Icon.GridSize,
        Height = Icon.GridSize,
        StrokeThickness = 1.5,
    };

    private static Button Caption(Icon icon, string tip)
    {
        var button = new Button
        {
            Content = icon,
            Width = 38,
            Height = 30,
            Padding = default,
            BorderThickness = default,
            CornerRadius = new CornerRadius(8),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
        };
        button.Classes.Add("caption");
        ToolTip.SetTip(button, tip);
        return button;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _window = TopLevel.GetTopLevel(this) as Window;
        if (_window is null) return;
        _window.PropertyChanged += OnWindowPropertyChanged;
        Update();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        if (_window is not null) _window.PropertyChanged -= OnWindowPropertyChanged;
        _window = null;
    }

    private void OnWindowPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == Window.WindowStateProperty || e.Property == Window.CanResizeProperty) Update();
    }

    private void Update()
    {
        if (_window is null) return;
        var maximized = _window.WindowState == WindowState.Maximized;
        _maximize.IsVisible = _window.CanResize;
        _maximizeIcon.Data = Geometry.Parse(maximized ? RestoreGlyph : MaximizeGlyph);
        ToolTip.SetTip(_maximize, maximized ? "Restore" : "Maximize");
    }

    /// <summary>For tests: the three buttons.</summary>
    internal (Button Minimize, Button Maximize, Button Close) Buttons => (_minimize, _maximize, _close);
}
