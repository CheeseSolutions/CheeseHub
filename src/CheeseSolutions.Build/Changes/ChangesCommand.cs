using System.Globalization;
using System.Text;

namespace CheeseSolutions.Build.Changes;

/// <summary>
/// <c>cheese changes …</c> and <c>cheese version</c> (ADR 0014). Exit codes: 0 done, 1 a problem in the repo
/// (reported on stderr), 2 a usage error.
/// </summary>
internal sealed class ChangesCommand(string root, TextWriter output, TextWriter error, TimeProvider clock)
{
    public const string Usage = """
               cheese changes add --type <type> --summary <text> [--slug <slug>] [--breaking]
               cheese changes check --base <ref> [--skip]
               cheese changes preview
               cheese changes release [--version <x.y.z>] [--date <yyyy-mm-dd>]
               cheese changes notes [<x.y.z>]
               cheese version [--nightly]
        """;

    public const string Help = """
        changes  Changelog fragments in changes/unreleased/ (versioning-changelog.md).
                 add      writes a fragment; type is added|changed|deprecated|removed|fixed|security.
                 check    fails when src/ changed since <ref> and no fragment was added or changed (CI; --skip for
                          the no-changelog label). Every fragment must parse.
                 preview  prints the next version's notes from the pending fragments.
                 release  prepends the next version's section to CHANGELOG.md, deletes the fragments and prints the
                          version. --version overrides the computed one; it must be above the latest release.
                 notes    prints a version's section of CHANGELOG.md (default: the newest): the release notes.
        version  Prints the next stable version (latest vX.Y.Z tag, bumped by the fragments), or with --nightly
                 X.Y.Z-nightly.YYYYMMDD[.N].
        """;

    private readonly Git _git = new(root);

    private DateOnly Today => DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);

    /// <summary>Runs <c>changes &lt;sub&gt; …</c> or <c>version …</c>.</summary>
    public int Run(string[] args)
    {
        try
        {
            return args switch
            {
                ["version", .. var rest] => Version(rest),
                ["changes", "add", .. var rest] => Add(rest),
                ["changes", "check", .. var rest] => Check(rest),
                ["changes", "preview"] => Preview(),
                ["changes", "release", .. var rest] => Release(rest),
                ["changes", "notes"] => Notes(null),
                ["changes", "notes", var v] => Notes(v),
                _ => UsageError(),
            };
        }
        catch (CommandException e)
        {
            error.WriteLine($"cheese {args[0]}: {e.Message}");
            return 1;
        }
    }

    private int Version(string[] args)
    {
        if (args is not ([] or ["--nightly"]))
        {
            return UsageError();
        }
        var versions = new Versions(_git, root);
        output.WriteLine(args is [] ? versions.NextStable() : versions.Nightly(Today));
        return 0;
    }

    private int Add(string[] args)
    {
        if (Options(args, ["--type", "--summary", "--slug"], ["--breaking"]) is not { } o
            || !o.TryGetValue("--type", out var type) || !o.TryGetValue("--summary", out var summary))
        {
            return UsageError();
        }
        if (!Fragment.Types.Contains(type))
        {
            throw new CommandException($"type '{type}' is not one of {string.Join(", ", Fragment.Types)}.");
        }
        var slug = o.TryGetValue("--slug", out var s) ? s : Slugify(summary);
        if (slug.Length == 0 || !slug.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-'))
        {
            throw new CommandException($"slug '{slug}' must be lower-case letters, digits and dashes.");
        }
        var path = Path.Combine(root, Fragment.Folder, slug + ".md");
        if (File.Exists(path))
        {
            throw new CommandException($"{Fragment.Folder}/{slug}.md already exists; pass another --slug.");
        }
        var text = Fragment.Render(type, o.ContainsKey("--breaking"), summary);
        Fragment.Parse(slug, text);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
        output.WriteLine($"{Fragment.Folder}/{slug}.md");
        return 0;
    }

    private int Check(string[] args)
    {
        if (Options(args, ["--base"], ["--skip"]) is not { } o || !o.TryGetValue("--base", out var baseRef))
        {
            return UsageError();
        }
        var fragments = Fragment.ReadAll(root);
        if (o.ContainsKey("--skip"))
        {
            output.WriteLine($"Fragment check skipped (no-changelog). {fragments.Count} pending fragment(s) parse.");
            return 0;
        }
        var range = baseRef + "...HEAD";
        var source = _git.Lines("diff", "--name-only", "--no-renames", range, "--", "src/").ToList();
        if (source.Count == 0)
        {
            output.WriteLine("No changes under src/: no fragment needed.");
            return 0;
        }
        var added = _git.Lines("diff", "--name-only", "--no-renames", "--diff-filter=AM", range, "--", Fragment.Folder + "/")
            .Where(p => p.EndsWith(".md", StringComparison.Ordinal) && !Path.GetFileName(p).StartsWith('.'))
            .ToList();
        if (added.Count > 0)
        {
            output.WriteLine($"src/ changed ({source.Count} file(s)); fragment(s): {string.Join(", ", added)}.");
            return 0;
        }
        throw new CommandException(
            $"src/ changed ({source.Count} file(s)) but no fragment was added in {Fragment.Folder}/. Add one for a "
            + "user-visible change (dotnet cheese changes add), or label the PR no-changelog if users see no difference.");
    }

    private int Preview()
    {
        var fragments = Fragment.ReadAll(root);
        if (fragments.Count == 0)
        {
            output.WriteLine("No pending changes.");
            return 0;
        }
        output.Write(Changelog.Notes(fragments));
        return 0;
    }

    private int Release(string[] args)
    {
        if (Options(args, ["--version", "--date"], []) is not { } o)
        {
            return UsageError();
        }
        var fragments = Fragment.ReadAll(root);
        var versions = new Versions(_git, root);
        SemVer version;
        if (o.TryGetValue("--version", out var given))
        {
            version = versions.Override(given);
        }
        else if (Fragment.BumpFor(fragments) is { } bump)
        {
            version = versions.LatestStable().Bump(bump);
        }
        else
        {
            throw new CommandException($"there are no fragments in {Fragment.Folder}/; pass --version to release anyway.");
        }
        var date = Today;
        if (o.TryGetValue("--date", out var d) && !DateOnly.TryParseExact(d, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
        {
            throw new CommandException($"--date '{d}' is not yyyy-mm-dd.");
        }

        var path = Path.Combine(root, Changelog.FileName);
        var existing = File.Exists(path) ? File.ReadAllText(path) : null;
        File.WriteAllText(path, Changelog.Prepend(existing, version, date, Changelog.Notes(fragments)), new UTF8Encoding(false));
        foreach (var f in fragments)
        {
            File.Delete(Path.Combine(root, Fragment.Folder, f.Slug + ".md"));
        }
        output.WriteLine(version);
        return 0;
    }

    private int Notes(string? version)
    {
        var path = Path.Combine(root, Changelog.FileName);
        if (!File.Exists(path))
        {
            throw new CommandException($"there is no {Changelog.FileName}.");
        }
        SemVer? v = null;
        if (version is not null)
        {
            v = SemVer.Parse(version.StartsWith('v') ? version[1..] : version) ?? throw new CommandException($"'{version}' is not a version.");
        }
        output.Write(Changelog.NotesOf(File.ReadAllText(path), v));
        return 0;
    }

    private int UsageError()
    {
        error.WriteLine("usage:\n" + Usage);
        return 2;
    }

    // --name value pairs and bare flags; null on anything else.
    private static Dictionary<string, string>? Options(string[] args, string[] valued, string[] flags)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 0; i < args.Length; i++)
        {
            if (flags.Contains(args[i]) && !result.ContainsKey(args[i]))
            {
                result[args[i]] = "";
            }
            else if (valued.Contains(args[i]) && i + 1 < args.Length && !result.ContainsKey(args[i]))
            {
                result[args[i]] = args[++i];
            }
            else
            {
                return null;
            }
        }
        return result;
    }

    // The first words of the summary: "Fix the crash on start." → "fix-the-crash-on-start".
    private static string Slugify(string summary)
    {
        var words = new string([.. summary.ToLowerInvariant().Select(c => char.IsAsciiLetterOrDigit(c) ? c : ' ')])
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Take(6);
        return string.Join('-', words);
    }
}
