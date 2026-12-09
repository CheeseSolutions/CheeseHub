using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using CheeseSolutions.Theme;
using Variant = CheeseSolutions.Theme.PaletteVariant;

namespace CheeseSolutions.Avalonia.Tests;

public sealed class CheeseThemeTests
{
    private static readonly string[] SuiteKeys = [.. CheeseTheme.Values(Variant.Dark, SuiteAccent.Amber, null, new Dictionary<string, VariantColor>()).Keys];

    private static CheeseTheme Create(SuiteAccent accent = SuiteAccent.Blue, string? choice = CheeseTheme.Dark, IReadOnlyDictionary<string, VariantColor>? appColors = null) =>
        new(Application.Current!, accent, choice, appColors) { TransitionDuration = TimeSpan.Zero };

    private static Color Resource(string key) => ((ISolidColorBrush)Application.Current!.Resources[key]!).Color;

    [AvaloniaFact]
    public void Every_key_is_a_resource_with_the_token_value()
    {
        var theme = Create(SuiteAccent.Rose, CheeseTheme.Light);
        var p = Tokens.Light;
        Assert.Equal(p.Background.ToColor(), Resource(ThemeKeys.Background));
        Assert.Equal(p.TextMuted.ToColor(), Resource(ThemeKeys.TextMuted));
        Assert.Equal(Rgba.Parse("#be185d").ToColor(), Resource(ThemeKeys.Accent));
        Assert.Equal(Rgba.Parse("#be185d").WithAlpha(Tokens.AccentAlphaMedium).ToColor(), Resource(ThemeKeys.AccentMedium));
        Assert.Equal(p.Danger.WithAlpha(Tokens.AccentAlphaSoft).ToColor(), Resource(ThemeKeys.DangerSoft));
        Assert.Equal(p.Syntax.Comment.ToColor(), Resource(ThemeKeys.SyntaxComment));
        Assert.Equal(p.Series[7].ToColor(), Resource(ThemeKeys.Series(7)));
        foreach (var key in SuiteKeys) Assert.Same(theme.Brush(key), Application.Current!.Resources[key]);
        Assert.Equal(44, SuiteKeys.Length); // 9 neutrals, accent foreground, scrim, 9 code, 4 × 4 tinted, 8 series
    }

    [AvaloniaFact]
    public void Fluent_keys_follow_the_palette_brushes()
    {
        var theme = Create();
        Assert.Same(theme.Brush(ThemeKeys.Raised), Application.Current!.Resources["MenuFlyoutPresenterBackground"]);
        Assert.Same(theme.Brush(ThemeKeys.Accent), Application.Current!.Resources["CheckBoxCheckBackgroundFillChecked"]);
        Assert.Equal(Tokens.Accent(SuiteAccent.Blue, Variant.Dark).ToColor(), Application.Current!.Resources["SystemAccentColor"]);
    }

    [AvaloniaFact]
    public void No_palette_key_hides_a_Fluent_key()
    {
        var fluent = new FluentTheme();
        foreach (var key in SuiteKeys)
        {
            foreach (var variant in new[] { ThemeVariant.Dark, ThemeVariant.Light })
                Assert.False(fluent.TryGetResource(key, variant, out _), $"Fluent defines '{key}'");
        }
    }

    [AvaloniaFact]
    public void Select_switches_every_brush_and_the_toolkit_variant()
    {
        var theme = Create();
        var changed = 0;
        theme.Changed += () => changed++;
        var brush = theme.Brush(ThemeKeys.Background);

        theme.Select(CheeseTheme.Light);
        Assert.Equal(Variant.Light, theme.Applied);
        Assert.Equal(Tokens.Light.Background.ToColor(), Resource(ThemeKeys.Background));
        Assert.Same(brush, theme.Brush(ThemeKeys.Background));
        Assert.Equal(ThemeVariant.Light, Application.Current!.RequestedThemeVariant);

        theme.Select(CheeseTheme.HighContrast);
        Assert.Equal(Tokens.HighContrast.Text.ToColor(), Resource(ThemeKeys.Text));
        Assert.Equal(ThemeVariant.Dark, Application.Current!.RequestedThemeVariant);
        Assert.Equal(2, changed);

        theme.Select("Purple");
        Assert.Equal(CheeseTheme.HighContrast, theme.Choice);
    }

    [AvaloniaFact]
    public void Preview_shows_a_choice_and_returns()
    {
        var theme = Create();
        theme.Preview(CheeseTheme.Light);
        Assert.Equal(Tokens.Light.Surface.ToColor(), Resource(ThemeKeys.Surface));
        Assert.Equal(CheeseTheme.Dark, theme.Choice);
        theme.Preview(null);
        Assert.Equal(Tokens.Dark.Surface.ToColor(), Resource(ThemeKeys.Surface));
    }

    [AvaloniaFact]
    public void An_unknown_choice_follows_the_system()
    {
        var theme = Create(choice: "Sepia");
        Assert.Equal(CheeseTheme.System, theme.Choice);
    }

    [AvaloniaFact]
    public void Accent_override_picks_a_readable_foreground_and_can_be_cleared()
    {
        var theme = Create(SuiteAccent.Rose);
        theme.SetAccentOverride(Rgba.Parse("#1e3a8a"));
        Assert.Equal(Rgba.Parse("#1e3a8a").ToColor(), Resource(ThemeKeys.Accent));
        Assert.Equal(Colors.White, Resource(ThemeKeys.AccentForeground));
        theme.SetAccentOverride(Rgba.Parse("#fde68a"));
        Assert.Equal(Tokens.Dark.AccentForeground.ToColor(), Resource(ThemeKeys.AccentForeground));
        theme.SetAccentOverride(null);
        Assert.Equal(Tokens.Accent(SuiteAccent.Rose, Variant.Dark).ToColor(), Resource(ThemeKeys.Accent));
    }

    [AvaloniaFact]
    public void App_colours_switch_with_the_palette()
    {
        var axisX = new VariantColor(Rgba.Parse("#f05252"), Rgba.Parse("#d02525"), Rgba.Parse("#ff6b6b"));
        var theme = Create(appColors: new Dictionary<string, VariantColor> { ["AxisX"] = axisX });
        Assert.Equal(axisX.Dark.ToColor(), Resource("AxisX"));
        theme.Select(CheeseTheme.Light);
        Assert.Equal(axisX.Light.ToColor(), theme.Color("AxisX"));
        Assert.Throws<ArgumentException>(() => Create(appColors: new Dictionary<string, VariantColor> { [ThemeKeys.Text] = axisX }));
    }

    [Fact]
    public void Series_keys_wrap()
    {
        Assert.Equal("Series1", ThemeKeys.Series(0));
        Assert.Equal("Series8", ThemeKeys.Series(7));
        Assert.Equal("Series1", ThemeKeys.Series(8));
        Assert.Equal("Series8", ThemeKeys.Series(-1));
    }
}
