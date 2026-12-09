using Avalonia;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Threading;
using CheeseSolutions.Theme;
using AvaloniaVariant = Avalonia.Styling.ThemeVariant;

namespace CheeseSolutions.Avalonia;

/// <summary>
/// The suite theme in an Avalonia app (docs/standards/theming.md, ADR 0017). Puts one mutable brush per
/// <see cref="ThemeKeys"/> key (and per app colour) into the application resources; controls use them through
/// <c>DynamicResource</c>, so a switch only animates the brushes' colours and the whole UI cross-fades. Fluent's own
/// keys point at the same brushes, so its controls follow.
/// </summary>
public sealed class CheeseTheme
{
    /// <summary>Follow the system: light or dark, and high contrast when the system asks for it.</summary>
    public const string System = "System";

    public const string Light = "Light";
    public const string Dark = "Dark";
    public const string HighContrast = "High contrast";

    /// <summary>What the user can pick, in menu order.</summary>
    public static IReadOnlyList<string> Choices { get; } = [System, Light, Dark, HighContrast];

    // Fluent's keys and the palette key each follows. Application resources win over the theme's.
    private static readonly (string Fluent, string Key)[] FluentAliases =
    [
        ("TextControlBackground", ThemeKeys.Background), ("TextControlBackgroundPointerOver", ThemeKeys.Background),
        ("TextControlBackgroundFocused", ThemeKeys.Background), ("TextControlBackgroundDisabled", ThemeKeys.Surface),
        ("TextControlBorderBrush", ThemeKeys.BorderStrong), ("TextControlBorderBrushPointerOver", ThemeKeys.TextMuted),
        ("TextControlBorderBrushFocused", ThemeKeys.Accent),
        ("TextControlForeground", ThemeKeys.Text), ("TextControlForegroundPointerOver", ThemeKeys.Text),
        ("TextControlForegroundFocused", ThemeKeys.Text), ("TextControlForegroundDisabled", ThemeKeys.TextFaint),
        ("TextControlPlaceholderForeground", ThemeKeys.TextMuted), ("TextControlPlaceholderForegroundPointerOver", ThemeKeys.TextMuted),
        ("TextControlPlaceholderForegroundFocused", ThemeKeys.TextMuted), ("TextControlSelectionHighlightColor", ThemeKeys.AccentStrong),
        ("MenuFlyoutPresenterBackground", ThemeKeys.Raised), ("MenuFlyoutPresenterBorderBrush", ThemeKeys.Border),
        ("MenuFlyoutItemBackgroundPointerOver", ThemeKeys.Hover), ("MenuFlyoutItemBackgroundPressed", ThemeKeys.Hover),
        ("MenuFlyoutItemForeground", ThemeKeys.Text), ("MenuFlyoutItemForegroundPointerOver", ThemeKeys.Text),
        ("MenuFlyoutItemForegroundPressed", ThemeKeys.Text), ("MenuFlyoutItemForegroundDisabled", ThemeKeys.TextFaint),
        ("MenuFlyoutSubItemChevron", ThemeKeys.TextMuted),
        ("FlyoutPresenterBackground", ThemeKeys.Raised), ("FlyoutBorderThemeBrush", ThemeKeys.Border),
        ("ToolTipBackground", ThemeKeys.Raised), ("ToolTipForeground", ThemeKeys.Text), ("ToolTipBorderBrush", ThemeKeys.Border),
        ("ComboBoxBackground", ThemeKeys.Background), ("ComboBoxBackgroundPointerOver", ThemeKeys.Hover),
        ("ComboBoxBorderBrush", ThemeKeys.BorderStrong), ("ComboBoxForeground", ThemeKeys.Text),
        ("ComboBoxDropDownBackground", ThemeKeys.Raised), ("ComboBoxDropDownBorderBrush", ThemeKeys.Border),
        ("ComboBoxItemBackgroundPointerOver", ThemeKeys.Hover), ("ComboBoxItemBackgroundSelected", ThemeKeys.AccentMedium),
        ("ComboBoxItemBackgroundSelectedPointerOver", ThemeKeys.AccentMedium), ("ComboBoxItemForeground", ThemeKeys.Text),
        ("ComboBoxItemForegroundSelected", ThemeKeys.Text), ("ComboBoxItemForegroundPointerOver", ThemeKeys.Text),
        ("CheckBoxForegroundUnchecked", ThemeKeys.Text), ("CheckBoxForegroundChecked", ThemeKeys.Text),
        ("CheckBoxForegroundUncheckedPointerOver", ThemeKeys.Text), ("CheckBoxForegroundCheckedPointerOver", ThemeKeys.Text),
        ("CheckBoxCheckBackgroundFillChecked", ThemeKeys.Accent), ("CheckBoxCheckBackgroundFillCheckedPointerOver", ThemeKeys.Accent),
        ("CheckBoxCheckBackgroundStrokeUnchecked", ThemeKeys.TextMuted),
        ("CheckBoxCheckGlyphForegroundChecked", ThemeKeys.AccentForeground),
        ("CheckBoxCheckGlyphForegroundCheckedPointerOver", ThemeKeys.AccentForeground),
        ("ScrollBarThumbFill", ThemeKeys.TextFaint), ("ScrollBarThumbFillPointerOver", ThemeKeys.TextMuted),
    ];

    private readonly Application _app;
    private readonly IReadOnlyDictionary<string, VariantColor> _appColors;
    private readonly Dictionary<string, SolidColorBrush> _brushes = [];
    private DispatcherTimer? _timer;

    /// <param name="app">The application whose resources receive the brushes.</param>
    /// <param name="accent">The app's suite accent (fleet.json <c>accent</c>).</param>
    /// <param name="choice">The saved <see cref="Choices"/> entry; anything else means <see cref="System"/>.</param>
    /// <param name="appColors">App tokens (resource key → value per variant); they switch and animate with the palette.</param>
    public CheeseTheme(Application app, SuiteAccent accent, string? choice = null, IReadOnlyDictionary<string, VariantColor>? appColors = null)
    {
        ArgumentNullException.ThrowIfNull(app);
        _app = app;
        _appColors = appColors ?? new Dictionary<string, VariantColor>();
        foreach (var key in _appColors.Keys)
        {
            if (Values(PaletteVariant.Dark, accent, null, new Dictionary<string, VariantColor>()).ContainsKey(key))
                throw new ArgumentException($"App colour '{key}' is a suite key", nameof(appColors));
        }
        Accent = accent;
        Choice = choice is not null && Choices.Contains(choice) ? choice : System;
        Applied = Resolve(Choice);
        foreach (var (key, color) in Values(Applied, Accent, AccentOverride, _appColors))
        {
            var brush = new SolidColorBrush(color);
            _brushes[key] = brush;
            app.Resources[key] = brush;
        }
        foreach (var (fluent, key) in FluentAliases) app.Resources[fluent] = _brushes[key];
        ApplyToolkitVariant();
        if (app.PlatformSettings is { } platform)
        {
            platform.ColorValuesChanged += (_, _) =>
            {
                if (Choice == System) Animate(Resolve(System));
            };
        }
    }

    /// <summary>The app's suite accent.</summary>
    public SuiteAccent Accent { get; }

    /// <summary>A colour used instead of the accent in every variant (CheeseFM's album tint), or null.</summary>
    public Rgba? AccentOverride { get; private set; }

    /// <summary>The user's choice, possibly <see cref="System"/>.</summary>
    public string Choice { get; private set; }

    /// <summary>The variant shown right now (can be a hover preview).</summary>
    public PaletteVariant Applied { get; private set; }

    /// <summary>The shared colours of <see cref="Applied"/>.</summary>
    public Palette Palette => Tokens.For(Applied);

    /// <summary>How long a switch cross-fades; zero switches at once.</summary>
    public TimeSpan TransitionDuration { get; set; } = TimeSpan.FromMilliseconds(250);

    /// <summary>Raised when <see cref="Choice"/> changes.</summary>
    public event Action? Changed;

    /// <summary>Raised on every animation frame and after an instant switch: custom-drawn controls redraw on it.</summary>
    public event Action? Tick;

    /// <summary>The brush for a <see cref="ThemeKeys"/> key or an app colour.</summary>
    public IBrush Brush(string key) => _brushes[key];

    /// <summary>The current colour of a <see cref="ThemeKeys"/> key or an app colour (mid-fade during a switch).</summary>
    public Color Color(string key) => _brushes[key].Color;

    public void Select(string choice)
    {
        if (!Choices.Contains(choice)) return;
        Choice = choice;
        Animate(Resolve(choice));
        Changed?.Invoke();
    }

    /// <summary>Shows <paramref name="choice"/> while hovering a menu entry; null goes back to <see cref="Choice"/>.</summary>
    public void Preview(string? choice) => Animate(Resolve(choice is not null && Choices.Contains(choice) ? choice : Choice));

    /// <summary>
    /// Uses <paramref name="color"/> as the accent (null: the suite accent again). The accent foreground becomes
    /// whichever of the suite's dark and white text reads better on it; check <see cref="Contrast"/> before passing a
    /// colour that has to read as text.
    /// </summary>
    public void SetAccentOverride(Rgba? color)
    {
        AccentOverride = color is { } c ? c with { A = 255 } : null;
        Animate(Applied, force: true);
    }

    private PaletteVariant Resolve(string choice) => choice switch
    {
        Light => PaletteVariant.Light,
        Dark => PaletteVariant.Dark,
        HighContrast => PaletteVariant.HighContrast,
        _ => _app.PlatformSettings?.GetColorValues() switch
        {
            { ContrastPreference: ColorContrastPreference.High } => PaletteVariant.HighContrast,
            { ThemeVariant: PlatformThemeVariant.Light } => PaletteVariant.Light,
            _ => PaletteVariant.Dark,
        },
    };

    private void ApplyToolkitVariant()
    {
        _app.RequestedThemeVariant = Applied == PaletteVariant.Light ? AvaloniaVariant.Light : AvaloniaVariant.Dark;
        _app.Resources["SystemAccentColor"] = (AccentOverride ?? Tokens.Accent(Accent, Applied)).ToColor();
    }

    private void Animate(PaletteVariant variant, bool force = false)
    {
        if (!force && variant == Applied && _timer is null) return;
        Applied = variant;
        ApplyToolkitVariant();
        var target = Values(variant, Accent, AccentOverride, _appColors);
        _timer?.Stop();
        _timer = null;
        if (TransitionDuration <= TimeSpan.Zero)
        {
            foreach (var (key, brush) in _brushes) brush.Color = target[key];
            Tick?.Invoke();
            return;
        }
        var from = _brushes.ToDictionary(kv => kv.Key, kv => kv.Value.Color);
        var started = DateTime.UtcNow;
        var duration = TransitionDuration;
        _timer = new DispatcherTimer(TimeSpan.FromMilliseconds(1000.0 / 120), DispatcherPriority.Render, (_, _) =>
        {
            var t = Math.Clamp((DateTime.UtcNow - started) / duration, 0, 1);
            var eased = 1 - Math.Pow(1 - t, 3); // ease-out cubic
            foreach (var (key, brush) in _brushes) brush.Color = Lerp(from[key], target[key], eased);
            Tick?.Invoke();
            if (t >= 1)
            {
                _timer?.Stop();
                _timer = null;
            }
        });
        _timer.Start();
    }

    /// <summary>Every key's colour in <paramref name="variant"/>.</summary>
    internal static Dictionary<string, Color> Values(PaletteVariant variant, SuiteAccent accent, Rgba? accentOverride, IReadOnlyDictionary<string, VariantColor> appColors)
    {
        var p = Tokens.For(variant);
        var a = accentOverride ?? Tokens.Accent(accent, variant);
        var accentFg = accentOverride is { } o ? ReadableOn(o) : p.AccentForeground;
        var v = new Dictionary<string, Color>
        {
            [ThemeKeys.Background] = p.Background.ToColor(),
            [ThemeKeys.Surface] = p.Surface.ToColor(),
            [ThemeKeys.Raised] = p.Raised.ToColor(),
            [ThemeKeys.Hover] = p.Hover.ToColor(),
            [ThemeKeys.Border] = p.Border.ToColor(),
            [ThemeKeys.BorderStrong] = p.BorderStrong.ToColor(),
            [ThemeKeys.Text] = p.Text.ToColor(),
            [ThemeKeys.TextMuted] = p.TextMuted.ToColor(),
            [ThemeKeys.TextFaint] = p.TextFaint.ToColor(),
            [ThemeKeys.AccentForeground] = accentFg.ToColor(),
            [ThemeKeys.Scrim] = p.Scrim.ToColor(),
            [ThemeKeys.SyntaxKeyword] = p.Syntax.Keyword.ToColor(),
            [ThemeKeys.SyntaxString] = p.Syntax.StringLiteral.ToColor(),
            [ThemeKeys.SyntaxNumber] = p.Syntax.Number.ToColor(),
            [ThemeKeys.SyntaxType] = p.Syntax.Type.ToColor(),
            [ThemeKeys.SyntaxFunction] = p.Syntax.Function.ToColor(),
            [ThemeKeys.SyntaxComment] = p.Syntax.Comment.ToColor(),
            [ThemeKeys.SyntaxMeta] = p.Syntax.Meta.ToColor(),
            [ThemeKeys.SyntaxPlain] = p.Syntax.Plain.ToColor(),
            [ThemeKeys.SyntaxPunctuation] = p.Syntax.Punctuation.ToColor(),
        };
        Tinted(v, ThemeKeys.Accent, a);
        Tinted(v, ThemeKeys.Danger, p.Danger);
        Tinted(v, ThemeKeys.Warning, p.Warning);
        Tinted(v, ThemeKeys.Success, p.Success);
        for (var i = 0; i < ThemeKeys.SeriesCount; i++) v[ThemeKeys.Series(i)] = p.Series[i].ToColor();
        foreach (var (key, color) in appColors) v[key] = color.For(variant).ToColor();
        return v;
    }

    private static void Tinted(Dictionary<string, Color> v, string key, Rgba c)
    {
        v[key] = c.ToColor();
        v[key + "Soft"] = c.WithAlpha(Tokens.AccentAlphaSoft).ToColor();
        v[key + "Medium"] = c.WithAlpha(Tokens.AccentAlphaMedium).ToColor();
        v[key + "Strong"] = c.WithAlpha(Tokens.AccentAlphaStrong).ToColor();
    }

    private static Rgba ReadableOn(Rgba c)
    {
        var dark = Tokens.Dark.AccentForeground;
        var white = Tokens.Light.AccentForeground;
        return Contrast.Ratio(dark, c) >= Contrast.Ratio(white, c) ? dark : white;
    }

    private static Color Lerp(Color a, Color b, double t) => global::Avalonia.Media.Color.FromArgb(
        (byte)Math.Round(a.A + (b.A - a.A) * t),
        (byte)Math.Round(a.R + (b.R - a.R) * t),
        (byte)Math.Round(a.G + (b.G - a.G) * t),
        (byte)Math.Round(a.B + (b.B - a.B) * t));
}
