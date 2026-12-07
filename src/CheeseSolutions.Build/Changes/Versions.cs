using System.Globalization;

namespace CheeseSolutions.Build.Changes;

/// <summary>
/// Works out release versions from the repo's tags and fragments (ADR 0004, ADR 0014). The only rule: a new stable
/// version is above the latest stable release tag <c>vX.Y.Z</c>.
/// </summary>
internal sealed class Versions(Git git, string root)
{
    /// <summary>The latest stable release, or 0.0.0 before the first one.</summary>
    public SemVer LatestStable() => git.ReleaseTags().Where(v => v.IsStable).DefaultIfEmpty(SemVer.Zero).Max()!;

    /// <summary>The next stable version from the pending fragments; a PATCH bump when there are none.</summary>
    public SemVer NextStable() => LatestStable().Bump(Fragment.BumpFor(Fragment.ReadAll(root)) ?? Bump.Patch);

    /// <summary><c>X.Y.Z-nightly.YYYYMMDD</c>, with <c>.N</c> (from 2) when that day already has a nightly tag.</summary>
    public SemVer Nightly(DateOnly day)
    {
        var next = NextStable();
        var stamp = "nightly." + day.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        var tags = git.ReleaseTags().ToHashSet();
        var candidate = next.WithPrerelease(stamp);
        for (var n = 2; tags.Contains(candidate); n++)
        {
            candidate = next.WithPrerelease($"{stamp}.{n}");
        }
        return candidate;
    }

    /// <summary>Checks a version given by hand (<c>--version</c>) for a stable release.</summary>
    public SemVer Override(string text)
    {
        var version = SemVer.Parse(text.StartsWith('v') ? text[1..] : text)
            ?? throw new CommandException($"'{text}' is not a version like 1.2.3.");
        if (!version.IsStable)
        {
            throw new CommandException($"{version}: a stable release has no prerelease part.");
        }
        var latest = LatestStable();
        return version > latest ? version : throw new CommandException($"{version} is not above the latest release, {latest}.");
    }
}
