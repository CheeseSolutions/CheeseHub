using CheeseSolutions.Build.Changes;

namespace CheeseSolutions.Build;

/// <summary>Values from the command line that the parser cannot check by itself.</summary>
internal static class Options
{
    /// <summary>A version given on the command line, with or without a leading v.</summary>
    public static SemVer Version(string text) =>
        SemVer.Parse(text.StartsWith('v') ? text[1..] : text) ?? throw new CommandException($"'{text}' is not a version like 1.2.3.");
}
