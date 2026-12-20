using CheeseSolutions.Build.Doctor;

namespace CheeseSolutions.Build.Sync;

/// <summary>A file the hub owns: its doctor id, its path in the app repo and the content it must have.</summary>
/// <param name="Expected">Null when the content cannot be known (a community file in an app without CheeseAppName).</param>
internal sealed record SyncedFile(string Id, string Requirement, string Path, string? Expected);

/// <summary>
/// The hub-owned files of an app repo (ADR 0014, step 8): doctor checks them, <c>cheese sync</c> writes them. One list,
/// so the two never disagree.
/// </summary>
internal static class SyncedFiles
{
    /// <summary>Copied from the hub's templates/; <c>CHEESEHUB_VERSION</c> becomes the repo's hub version (the tool pin).</summary>
    /// <remarks><c>changes/unreleased/.gitkeep</c> keeps the fragment folder in git when a release consumes every fragment.</remarks>
    public static readonly string[] Managed = [".editorconfig", ".gitattributes", ".github/workflows/dco.yml", ".github/workflows/nightly.yml", ".github/workflows/nightly-watch.yml", ".github/workflows/changelog-label.yml", Changes.Fragment.Keep, ".claude/suite.md", ".claude/settings.json"];

    /// <summary>The line in an app's CLAUDE.md that brings in the suite's AI rules (ADR 0025).</summary>
    public const string ClaudeImport = "@.claude/suite.md";

    /// <summary>The token in a managed file that stands for the hub version.</summary>
    public const string VersionToken = "CHEESEHUB_VERSION";

    /// <summary>Copied from the hub's templates/ with {{App}} replaced by the app's name.</summary>
    public static readonly string[] Community = ["CONTRIBUTING.md", "SECURITY.md", "CODE_OF_CONDUCT.md"];

    /// <param name="hubVersion">The repo's hub version (its cheese tool pin): the version in hub workflow refs.</param>
    public static IEnumerable<SyncedFile> For(string? app, string hubVersion)
    {
        foreach (var file in Managed)
        {
            yield return new($"managed-file:{file}", "R24", file, Templates.Read("templates/" + file).Replace(VersionToken, hubVersion, StringComparison.Ordinal));
        }
        foreach (var file in Community)
        {
            yield return new($"community-file:{file}", "R29", file,
                app is null ? null : Templates.Read("templates/" + file).Replace("{{App}}", app, StringComparison.Ordinal));
        }
    }
}
