namespace CheeseSolutions.Updater;

/// <summary>Release versions and channels (CheeseHub ADR 0014: <c>X.Y.Z</c>, <c>X.Y.Z-nightly.YYYYMMDD[.N]</c>).</summary>
public static class Versions
{
    /// <summary>The suffix of a nightly Velopack channel: <c>linux-x64-nightly</c>.</summary>
    public const string NightlySuffix = "-nightly";

    public static bool IsNightlyChannel(string? channel) =>
        channel is not null && channel.EndsWith(NightlySuffix, StringComparison.Ordinal);

    /// <summary>The stable channel of a channel: <c>linux-x64-nightly</c> → <c>linux-x64</c>.</summary>
    public static string StableChannel(string channel) =>
        IsNightlyChannel(channel) ? channel[..^NightlySuffix.Length] : channel;

    public static bool IsNightlyVersion(string version) => version.Contains("-nightly", StringComparison.Ordinal);

    /// <summary>
    /// Compares release versions ("1.2.3", "v1.2.3", "1.2.3-beta.1"). A pre-release sorts before its release;
    /// anything unparsable compares as older, so a malformed tag never offers itself.
    /// </summary>
    public static int Compare(string a, string b)
    {
        var (pa, pb) = (Parse(a), Parse(b));
        if (pa is null || pb is null) return pa is null ? (pb is null ? 0 : -1) : 1;
        var byNumber = pa.Value.Core.CompareTo(pb.Value.Core);
        if (byNumber != 0) return byNumber;
        return (pa.Value.Pre, pb.Value.Pre) switch
        {
            (null, null) => 0,
            (null, _) => 1,
            (_, null) => -1,
            var (x, y) => ComparePre(x, y),
        };
    }

    private static (Version Core, string? Pre)? Parse(string s)
    {
        s = s.Trim().TrimStart('v', 'V');
        var plus = s.IndexOf('+', StringComparison.Ordinal);
        if (plus >= 0) s = s[..plus];
        var dash = s.IndexOf('-', StringComparison.Ordinal);
        var core = dash < 0 ? s : s[..dash];
        var pre = dash < 0 ? null : s[(dash + 1)..];
        if (!Version.TryParse(core.Contains('.', StringComparison.Ordinal) ? core : core + ".0", out var v)) return null;
        return (new Version(v.Major, v.Minor, Math.Max(v.Build, 0)), pre);
    }

    // SemVer: dot-separated identifiers, numeric ones compared as numbers (nightly.20261209.2 > nightly.20261209).
    private static int ComparePre(string a, string b)
    {
        var (xs, ys) = (a.Split('.'), b.Split('.'));
        for (var i = 0; i < Math.Min(xs.Length, ys.Length); i++)
        {
            var (x, y) = (xs[i], ys[i]);
            var order = (long.TryParse(x, out var nx), long.TryParse(y, out var ny)) switch
            {
                (true, true) => nx.CompareTo(ny),
                (true, false) => -1,
                (false, true) => 1,
                _ => string.CompareOrdinal(x, y),
            };
            if (order != 0) return Math.Sign(order);
        }
        return xs.Length.CompareTo(ys.Length);
    }
}
