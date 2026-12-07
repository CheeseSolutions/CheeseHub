using System.Globalization;
using System.Text;
using CheeseSolutions.Build.Doctor;

namespace CheeseSolutions.Build.Changes;

/// <summary>
/// <c>CHANGELOG.md</c> in the Keep a Changelog 1.1 format: newest version first, one <c>## [x.y.z] - yyyy-mm-dd</c>
/// section each, with <c>### Added</c> … <c>### Security</c> subsections. The text under a version's heading is its
/// release notes (GitHub release body, the in-app "What's new").
/// </summary>
internal static class Changelog
{
    public const string FileName = "CHANGELOG.md";

    public const string Header = """
        # Changelog

        All notable changes to this project are documented in this file. The format is based on
        [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to
        [Semantic Versioning](https://semver.org/spec/v2.0.0.html). It is generated from `changes/unreleased/` at each
        release (`dotnet cheese changes release`).

        """;

    /// <summary>The notes for a set of fragments: one subsection per type, in Keep a Changelog order.</summary>
    public static string Notes(IReadOnlyList<Fragment> fragments)
    {
        if (fragments.Count == 0)
        {
            return "No user-visible changes.\n";
        }
        var text = new StringBuilder();
        foreach (var type in Fragment.Types)
        {
            var entries = fragments.Where(f => f.Type == type).OrderBy(f => !f.Breaking).ThenBy(f => f.Slug, StringComparer.Ordinal).ToList();
            if (entries.Count == 0)
            {
                continue;
            }
            if (text.Length > 0)
            {
                text.Append('\n');
            }
            text.Append("### ").Append(char.ToUpperInvariant(type[0])).Append(type.AsSpan(1)).Append('\n');
            var afterDetail = false;
            foreach (var f in entries)
            {
                // A blank line separates an entry with detail from the next one (Markdown: the detail stays inside its bullet).
                text.Append(afterDetail ? "\n- " : "- ").Append(f.Breaking ? "**Breaking:** " : "").Append(f.Summary).Append('\n');
                afterDetail = f.Detail is not null;
                if (f.Detail is not null)
                {
                    text.Append('\n');
                    foreach (var line in f.Detail.Split('\n'))
                    {
                        text.Append(line.Length == 0 ? "" : "  " + line).Append('\n');
                    }
                }
            }
        }
        return text.ToString().TrimEnd('\n') + "\n";
    }

    public static string Heading(SemVer version, DateOnly date) =>
        $"## [{version}] - {date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}";

    /// <summary>The changelog with a new section on top (below the header); a missing file starts from the header.</summary>
    public static string Prepend(string? changelog, SemVer version, DateOnly date, string notes)
    {
        var text = changelog is null ? Header : Templates.Normalize(changelog);
        if (Versions(text).Contains(version))
        {
            throw new ChangesException($"{FileName} already has a section for {version}.");
        }
        var section = $"{Heading(version, date)}\n\n{notes.TrimEnd('\n')}\n\n";
        var first = FirstVersionHeading(text);
        return first < 0 ? text.TrimEnd('\n') + "\n\n" + section.TrimEnd('\n') + "\n" : text[..first] + section + text[first..];
    }

    /// <summary>The notes of one version's section, or of the newest one when <paramref name="version"/> is null.</summary>
    public static string NotesOf(string changelog, SemVer? version)
    {
        var lines = Templates.Normalize(changelog).Split('\n');
        var start = Array.FindIndex(lines, l => ParseHeading(l) is { } v && (version is null || v == version));
        if (start < 0)
        {
            throw new ChangesException(version is null ? $"{FileName} has no version section." : $"{FileName} has no section for {version}.");
        }
        var end = Array.FindIndex(lines, start + 1, l => l.StartsWith("## ", StringComparison.Ordinal));
        var body = lines[(start + 1)..(end < 0 ? lines.Length : end)];
        return string.Join('\n', body).Trim('\n') + "\n";
    }

    /// <summary>The versions with a section, newest (topmost) first.</summary>
    public static IReadOnlyList<SemVer> Versions(string changelog) =>
        [.. Templates.Normalize(changelog).Split('\n').Select(ParseHeading).OfType<SemVer>()];

    private static int FirstVersionHeading(string text)
    {
        var offset = 0;
        foreach (var line in text.Split('\n'))
        {
            if (line.StartsWith("## ", StringComparison.Ordinal))
            {
                return offset;
            }
            offset += line.Length + 1;
        }
        return -1;
    }

    // "## [1.2.3] - 2026-12-07" → 1.2.3; "## [Unreleased]" and other headings → null.
    private static SemVer? ParseHeading(string line)
    {
        if (!line.StartsWith("## [", StringComparison.Ordinal))
        {
            return null;
        }
        var close = line.IndexOf(']', StringComparison.Ordinal);
        return close < 0 ? null : SemVer.Parse(line[4..close]);
    }
}
