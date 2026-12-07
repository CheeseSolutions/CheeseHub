using CheeseSolutions.Build.Doctor;

namespace CheeseSolutions.Build.Changes;

/// <summary>
/// A changelog fragment, <c>changes/unreleased/&lt;slug&gt;.md</c> (versioning-changelog.md): front matter with
/// <c>type</c> and an optional <c>breaking</c>, then the user-facing entry (its first paragraph, which may be wrapped
/// over several lines) and optional detail paragraphs.
/// </summary>
internal sealed record Fragment(string Slug, string Type, bool Breaking, string Summary, string? Detail)
{
    public const string Folder = "changes/unreleased";

    /// <summary>The types in Keep a Changelog's section order.</summary>
    public static readonly string[] Types = ["added", "changed", "deprecated", "removed", "fixed", "security"];

    public Bump Bump => Breaking ? Bump.Major : Type is "fixed" or "security" ? Bump.Patch : Bump.Minor;

    /// <summary>Parses one fragment; throws <see cref="ChangesException"/> naming the file when it is malformed.</summary>
    public static Fragment Parse(string slug, string text)
    {
        var file = $"{Folder}/{slug}.md";
        var lines = Templates.Normalize(text).Split('\n');
        if (lines is not ["---", ..])
        {
            throw new ChangesException($"{file}: must start with a '---' front matter line.");
        }
        var end = Array.IndexOf(lines, "---", 1);
        if (end < 0)
        {
            throw new ChangesException($"{file}: the front matter has no closing '---' line.");
        }

        string? type = null;
        var breaking = false;
        foreach (var raw in lines[1..end])
        {
            var hash = raw.IndexOf('#', StringComparison.Ordinal);
            var line = (hash < 0 ? raw : raw[..hash]).Trim();
            if (line.Length == 0)
            {
                continue;
            }
            var colon = line.IndexOf(':', StringComparison.Ordinal);
            var key = colon < 0 ? line : line[..colon].Trim();
            var value = colon < 0 ? "" : line[(colon + 1)..].Trim();
            switch (key)
            {
                case "type" when Types.Contains(value):
                    type = value;
                    break;
                case "type":
                    throw new ChangesException($"{file}: type '{value}' is not one of {string.Join(", ", Types)}.");
                case "breaking" when value is "true" or "false":
                    breaking = value == "true";
                    break;
                case "breaking":
                    throw new ChangesException($"{file}: breaking must be true or false (got '{value}').");
                default:
                    throw new ChangesException($"{file}: unknown front matter key '{key}' (allowed: type, breaking).");
            }
        }
        if (type is null)
        {
            throw new ChangesException($"{file}: the front matter has no type.");
        }

        var paragraphs = Paragraphs(lines[(end + 1)..]);
        if (paragraphs.Count == 0)
        {
            throw new ChangesException($"{file}: has no entry text after the front matter.");
        }
        var summary = string.Join(' ', paragraphs[0].Select(l => l.Trim()));
        var detail = paragraphs.Count > 1 ? string.Join("\n\n", paragraphs.Skip(1).Select(p => string.Join('\n', p))) : null;
        return new(slug, type, breaking, summary, detail);
    }

    /// <summary>Every fragment in the repo, ordered by slug. Dot files (<c>.gitkeep</c>) and README.md are not fragments.</summary>
    public static IReadOnlyList<Fragment> ReadAll(string root)
    {
        var dir = Path.Combine(root, Folder);
        if (!Directory.Exists(dir))
        {
            return [];
        }
        return [.. Directory.EnumerateFiles(dir, "*.md")
            .Where(p => Path.GetFileName(p) is var n && !n.StartsWith('.') && !n.Equals("README.md", StringComparison.OrdinalIgnoreCase))
            .Order(StringComparer.Ordinal)
            .Select(p => Parse(Path.GetFileNameWithoutExtension(p), File.ReadAllText(p)))];
    }

    /// <summary>The bump the fragments ask for, or null when there are none.</summary>
    public static Bump? BumpFor(IReadOnlyList<Fragment> fragments) => fragments.Count == 0 ? null : fragments.Max(f => f.Bump);

    /// <summary>The text of a new fragment.</summary>
    public static string Render(string type, bool breaking, string summary) =>
        $"---\ntype: {type}\n{(breaking ? "breaking: true\n" : "")}---\n{summary.Trim()}\n";

    private static List<List<string>> Paragraphs(IEnumerable<string> lines)
    {
        var result = new List<List<string>>();
        var current = new List<string>();
        foreach (var line in lines)
        {
            if (line.Trim().Length == 0)
            {
                if (current.Count > 0)
                {
                    result.Add(current);
                    current = [];
                }
            }
            else
            {
                current.Add(line.TrimEnd());
            }
        }
        if (current.Count > 0)
        {
            result.Add(current);
        }
        return result;
    }
}

/// <summary>A problem with the repo's fragments, changelog or tags that the user has to fix; exits 1.</summary>
internal sealed class ChangesException(string message) : Exception(message);
