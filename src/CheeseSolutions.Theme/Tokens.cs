namespace CheeseSolutions.Theme;

/// <summary>The three variants every token has a value for.</summary>
public enum PaletteVariant
{
    Dark,
    Light,
    HighContrast,
}

/// <summary>The suite's app accents (ADR 0017): each app uses exactly one (fleet.json <c>accent</c>).</summary>
public enum SuiteAccent
{
    /// <summary>CheeseGit, and the suite brand.</summary>
    Amber,

    /// <summary>CheeseFM.</summary>
    Rose,

    /// <summary>CheeseCAD.</summary>
    Blue,

    /// <summary>Free.</summary>
    Violet,

    /// <summary>Free.</summary>
    Teal,

    /// <summary>RiffRind (ADR 0024). Close to danger in hue: danger always comes with its icon or word.</summary>
    Red,
}

/// <summary>Colours for code (diffs, script editors). One set for the suite.</summary>
public sealed record SyntaxColors(
    Rgba Keyword, Rgba StringLiteral, Rgba Number, Rgba Type, Rgba Function, Rgba Comment, Rgba Meta, Rgba Plain, Rgba Punctuation);

/// <summary>Every shared colour of one variant. The app adds its accent (<see cref="Tokens.Accent"/>).</summary>
public sealed record Palette(
    PaletteVariant Variant,
    Rgba Background,
    Rgba Surface,
    Rgba Raised,
    Rgba Hover,
    Rgba Border,
    Rgba BorderStrong,
    Rgba Text,
    Rgba TextMuted,
    Rgba TextFaint,
    Rgba AccentForeground,
    Rgba Danger,
    Rgba Warning,
    Rgba Success,
    Rgba Scrim,
    SyntaxColors Syntax,
    IReadOnlyList<Rgba> Series);

/// <summary>
/// The suite's design tokens (theme/tokens.json, ADR 0017). Neutrals, status, code and series colours come from
/// <see cref="For"/>; the app's accent from <see cref="Accent"/>, with its soft, medium and strong tints.
/// </summary>
public static partial class Tokens
{
    /// <summary>All shared colours of <paramref name="variant"/>.</summary>
    public static Palette For(PaletteVariant variant) => variant switch
    {
        PaletteVariant.Dark => Dark,
        PaletteVariant.Light => Light,
        PaletteVariant.HighContrast => HighContrast,
        _ => throw new ArgumentOutOfRangeException(nameof(variant)),
    };

    /// <summary>The accent's value in <paramref name="variant"/>; text on it uses <see cref="Palette.AccentForeground"/>.</summary>
    public static Rgba Accent(SuiteAccent accent, PaletteVariant variant) => Accents[(int)accent][(int)variant];

    /// <summary>The accent at <see cref="AccentAlphaSoft"/>: hover rows, selected chips.</summary>
    public static Rgba AccentSoft(SuiteAccent accent, PaletteVariant variant) => Accent(accent, variant).WithAlpha(AccentAlphaSoft);

    /// <summary>The accent at <see cref="AccentAlphaMedium"/>: selected rows.</summary>
    public static Rgba AccentMedium(SuiteAccent accent, PaletteVariant variant) => Accent(accent, variant).WithAlpha(AccentAlphaMedium);

    /// <summary>The accent at <see cref="AccentAlphaStrong"/>: text selection, pressed states.</summary>
    public static Rgba AccentStrong(SuiteAccent accent, PaletteVariant variant) => Accent(accent, variant).WithAlpha(AccentAlphaStrong);
}
