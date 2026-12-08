using System.Text;

namespace CheeseSolutions.Build.Changes;

/// <summary>
/// <c>cheese changes …</c> and <c>cheese version</c> (ADR 0014). The command line is parsed in <see cref="Cli"/>; a
/// problem in the repo throws <see cref="CommandException"/>.
/// </summary>
internal sealed class ChangesCommand(string root, TextWriter output, TimeProvider clock)
{
    private readonly Git _git = new(root);

    private DateOnly Today => DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);

    public void Version(bool nightly, bool changelog)
    {
        if (changelog)
        {
            ChangelogVersion();
            return;
        }
        var versions = new Versions(_git, root);
        output.WriteLine(nightly ? versions.Nightly(Today) : versions.NextStable());
    }

    // The newest CHANGELOG.md section's version, or nothing when it is already tagged: what a merged release PR asks for.
    private void ChangelogVersion()
    {
        var path = Path.Combine(root, Changelog.FileName);
        var versions = File.Exists(path) ? Changelog.Versions(File.ReadAllText(path)) : [];
        var newest = versions.Count > 0 ? versions[0] : null;
        if (newest is not null && !_git.ReleaseTags().Contains(newest))
        {
            output.WriteLine(newest);
        }
    }

    public void Add(string type, string summary, string? slug, bool breaking)
    {
        slug ??= Slugify(summary);
        if (slug.Length == 0 || !slug.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-'))
        {
            throw new CommandException($"slug '{slug}' must be lower-case letters, digits and dashes.");
        }
        var path = Path.Combine(root, Fragment.Folder, slug + ".md");
        if (File.Exists(path))
        {
            throw new CommandException($"{Fragment.Folder}/{slug}.md already exists; pass another --slug.");
        }
        var text = Fragment.Render(type, breaking, summary);
        Fragment.Parse(slug, text);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
        output.WriteLine($"{Fragment.Folder}/{slug}.md");
    }

    /// <summary>Exit code 1 (an exception) when <c>src/</c> changed since <paramref name="baseRef"/> without a fragment.</summary>
    public void Check(string baseRef, bool skip)
    {
        var fragments = Fragment.ReadAll(root);
        if (skip)
        {
            output.WriteLine($"Fragment check skipped (no-changelog). {fragments.Count} pending fragment(s) parse.");
            return;
        }
        var range = baseRef + "...HEAD";
        var source = _git.Lines("diff", "--name-only", "--no-renames", range, "--", "src/").ToList();
        if (source.Count == 0)
        {
            output.WriteLine("No changes under src/: no fragment needed.");
            return;
        }
        var added = _git.Lines("diff", "--name-only", "--no-renames", "--diff-filter=AM", range, "--", Fragment.Folder + "/")
            .Where(p => p.EndsWith(".md", StringComparison.Ordinal) && !Path.GetFileName(p).StartsWith('.'))
            .ToList();
        if (added.Count > 0)
        {
            output.WriteLine($"src/ changed ({source.Count} file(s)); fragment(s): {string.Join(", ", added)}.");
            return;
        }
        throw new CommandException(
            $"src/ changed ({source.Count} file(s)) but no fragment was added in {Fragment.Folder}/. Add one for a "
            + "user-visible change (dotnet cheese changes add), or label the PR no-changelog if users see no difference.");
    }

    public void Preview()
    {
        var fragments = Fragment.ReadAll(root);
        output.Write(fragments.Count == 0 ? "No pending changes.\n" : Changelog.Notes(fragments));
    }

    public void Release(string? versionText, DateOnly? date)
    {
        var fragments = Fragment.ReadAll(root);
        var versions = new Versions(_git, root);
        SemVer version;
        if (versionText is not null)
        {
            version = versions.Override(versionText);
        }
        else if (Fragment.BumpFor(fragments) is { } bump)
        {
            version = versions.LatestStable().Bump(bump);
        }
        else
        {
            throw new CommandException($"there are no fragments in {Fragment.Folder}/; pass --version to release anyway.");
        }

        var path = Path.Combine(root, Changelog.FileName);
        var existing = File.Exists(path) ? File.ReadAllText(path) : null;
        File.WriteAllText(path, Changelog.Prepend(existing, version, date ?? Today, Changelog.Notes(fragments)), new UTF8Encoding(false));
        foreach (var f in fragments)
        {
            File.Delete(Path.Combine(root, Fragment.Folder, f.Slug + ".md"));
        }
        // Without it, the release commit would drop the emptied folder and doctor would fail R26.
        var keep = Path.Combine(root, Fragment.Keep);
        if (!File.Exists(keep))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(keep)!);
            File.WriteAllText(keep, "");
        }
        output.WriteLine(version);
    }

    public void Notes(string? version)
    {
        var path = Path.Combine(root, Changelog.FileName);
        if (!File.Exists(path))
        {
            throw new CommandException($"there is no {Changelog.FileName}.");
        }
        output.Write(Changelog.NotesOf(File.ReadAllText(path), version is null ? null : Options.Version(version)));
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
