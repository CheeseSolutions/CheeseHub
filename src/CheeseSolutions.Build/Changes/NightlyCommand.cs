using System.Text;

namespace CheeseSolutions.Build.Changes;

/// <summary>
/// <c>cheese nightly</c> (ADR 0004, ADR 0014): decides, the workflow acts. Prints <c>key=value</c> lines that a
/// workflow can append to its outputs as they are:
/// <list type="bullet">
/// <item><c>due</c>: <c>false</c> when HEAD already carries a release tag (an earlier nightly or a stable release).</item>
/// <item><c>version</c>: <c>X.Y.Z-nightly.YYYYMMDD[.N]</c>.</item>
/// <item><c>prune</c>: the nightly tags beyond the newest <c>--keep</c> (counting the new one when due), space-separated.</item>
/// </list>
/// <c>--notes</c> writes the release notes: the pending fragments and the commits since the last release tag.
/// </summary>
internal sealed class NightlyCommand(string root, TextWriter output, TimeProvider clock)
{
    private readonly Git _git = new(root);

    public void Run(int keep, string? notesFile)
    {
        if (keep < 1)
        {
            throw new CommandException("--keep must be at least 1.");
        }
        var head = _git.Run("rev-parse", "HEAD").Trim();
        var atHead = _git.Lines("tag", "--points-at", "HEAD", "--list", "v*").Where(t => SemVer.Parse(t[1..]) is not null).ToList();
        var due = atHead.Count == 0;
        var version = new Versions(_git, root).Nightly(DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime));
        var nightlies = _git.ReleaseTags().Where(IsNightly).OrderDescending().ToList();
        var prune = nightlies.Skip(due ? keep - 1 : keep).Select(v => "v" + v);

        output.WriteLine($"due={(due ? "true" : "false")}");
        output.WriteLine($"version={version}");
        output.WriteLine($"prune={string.Join(' ', prune)}");
        output.WriteLine($"reason={(due ? $"main has changed since the last release tag" : $"HEAD is already released as {string.Join(", ", atHead)}")}");

        if (notesFile is not null)
        {
            File.WriteAllText(Path.GetFullPath(notesFile, root), Notes(head), new UTF8Encoding(false));
        }
    }

    private static bool IsNightly(SemVer v) => v.Prerelease?.StartsWith("nightly.", StringComparison.Ordinal) == true;

    private string Notes(string head)
    {
        var text = new StringBuilder();
        text.Append("A nightly build of `").Append(head[..Math.Min(10, head.Length)])
            .Append("`: not a stable release. It updates only to newer nightlies.\n\n## Pending changes\n\n");
        var fragments = Fragment.ReadAll(root);
        text.Append(fragments.Count == 0 ? "No user-visible changes yet.\n" : Changelog.Notes(fragments));

        // The commits since the newest release tag of any kind that HEAD descends from.
        var since = _git.Run("describe", "--tags", "--abbrev=0", "--match", "v*", "HEAD", "--always").Trim();
        var range = SemVer.Parse(since.StartsWith('v') ? since[1..] : "") is not null ? since + "..HEAD" : "HEAD";
        var commits = _git.Lines("log", "--no-merges", "--format=%h %s", "-n", "50", range).ToList();
        text.Append("\n## Commits").Append(range == "HEAD" ? "" : $" since {since}").Append("\n\n");
        foreach (var commit in commits)
        {
            var space = commit.IndexOf(' ', StringComparison.Ordinal);
            text.Append("- ").Append(commit[(space + 1)..]).Append(" (`").Append(commit[..space]).Append("`)\n");
        }
        if (commits.Count == 0)
        {
            text.Append("None.\n");
        }
        return text.ToString();
    }
}
