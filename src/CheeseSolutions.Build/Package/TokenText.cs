using System.Text.RegularExpressions;

namespace CheeseSolutions.Build.Package;

/// <summary>The <c>@TOKEN@</c> placeholders in packaging templates (<c>packaging/**/*.in</c>, <c>nfpm.yaml</c>).</summary>
internal static partial class TokenText
{
    /// <summary>Replaces each known token; unknown ones stay, for <see cref="Left"/>.</summary>
    public static string Fill(string text, IReadOnlyDictionary<string, string> tokens) =>
        Token().Replace(text, m => tokens.TryGetValue(m.Groups[1].Value, out var v) ? v : m.Value);

    /// <summary>The tokens still in <paramref name="text"/>.</summary>
    public static IReadOnlyList<string> Left(string text) => Token().Matches(text).Select(m => m.Value).Distinct().ToList();

    [GeneratedRegex("@([A-Z][A-Z0-9_]*)@")]
    private static partial Regex Token();
}
