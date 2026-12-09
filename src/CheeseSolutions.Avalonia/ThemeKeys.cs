namespace CheeseSolutions.Avalonia;

/// <summary>
/// The application resource keys <see cref="CheeseTheme"/> fills: one brush each, for <c>{DynamicResource Key}</c>.
/// Named after theme/tokens.json (ADR 0017).
/// </summary>
public static class ThemeKeys
{
    public const string Background = "Background";
    public const string Surface = "Surface";
    public const string Raised = "Raised";
    public const string Hover = "Hover";
    public const string Border = "Border";
    public const string BorderStrong = "BorderStrong";
    public const string Text = "Text";
    public const string TextMuted = "TextMuted";
    public const string TextFaint = "TextFaint";

    public const string Accent = "Accent";
    public const string AccentForeground = "AccentForeground";
    public const string AccentSoft = "AccentSoft";
    public const string AccentMedium = "AccentMedium";
    public const string AccentStrong = "AccentStrong";

    public const string Danger = "Danger";
    public const string DangerSoft = "DangerSoft";
    public const string DangerMedium = "DangerMedium";
    public const string DangerStrong = "DangerStrong";
    public const string Warning = "Warning";
    public const string WarningSoft = "WarningSoft";
    public const string WarningMedium = "WarningMedium";
    public const string WarningStrong = "WarningStrong";
    public const string Success = "Success";
    public const string SuccessSoft = "SuccessSoft";
    public const string SuccessMedium = "SuccessMedium";
    public const string SuccessStrong = "SuccessStrong";

    public const string Scrim = "Scrim";

    public const string SyntaxKeyword = "SyntaxKeyword";
    public const string SyntaxString = "SyntaxString";
    public const string SyntaxNumber = "SyntaxNumber";
    public const string SyntaxType = "SyntaxType";
    public const string SyntaxFunction = "SyntaxFunction";
    public const string SyntaxComment = "SyntaxComment";
    public const string SyntaxMeta = "SyntaxMeta";
    public const string SyntaxPlain = "SyntaxPlain";
    public const string SyntaxPunctuation = "SyntaxPunctuation";

    /// <summary>Series colour <paramref name="index"/> (0–7, wraps): <c>Series1</c> … <c>Series8</c>.</summary>
    public static string Series(int index) => "Series" + (((index % SeriesCount) + SeriesCount) % SeriesCount + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);

    public const int SeriesCount = 8;
}
