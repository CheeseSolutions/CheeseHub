using System.Globalization;

namespace CheeseSolutions.Build.Changes;

/// <summary>
/// A SemVer 2.0 version <c>MAJOR.MINOR.PATCH[-PRERELEASE]</c>, the only form a release tag <c>v&lt;version&gt;</c> may
/// take (versioning-changelog.md). Build metadata is not used.
/// </summary>
internal sealed record SemVer(int Major, int Minor, int Patch, string? Prerelease = null) : IComparable<SemVer>
{
    public static readonly SemVer Zero = new(0, 0, 0);

    public bool IsStable => Prerelease is null;

    public static SemVer? Parse(string text)
    {
        var dash = text.IndexOf('-', StringComparison.Ordinal);
        var core = dash < 0 ? text : text[..dash];
        var pre = dash < 0 ? null : text[(dash + 1)..];
        var parts = core.Split('.');
        if (parts.Length != 3 || !parts.All(IsNumber))
        {
            return null;
        }
        if (pre is not null && (pre.Length == 0 || pre.Split('.').Any(p => p.Length == 0 || !p.All(c => char.IsAsciiLetterOrDigit(c) || c == '-'))))
        {
            return null;
        }
        return new(int.Parse(parts[0], CultureInfo.InvariantCulture), int.Parse(parts[1], CultureInfo.InvariantCulture),
            int.Parse(parts[2], CultureInfo.InvariantCulture), pre);
    }

    /// <summary>The next version for a bump: before 1.0 a breaking change bumps MINOR (versioning-changelog.md).</summary>
    public SemVer Bump(Bump bump) => bump switch
    {
        Changes.Bump.Major when Major > 0 => new(Major + 1, 0, 0),
        Changes.Bump.Major or Changes.Bump.Minor => new(Major, Minor + 1, 0),
        _ => new(Major, Minor, Patch + 1),
    };

    public SemVer WithPrerelease(string? prerelease) => this with { Prerelease = prerelease };

    public int CompareTo(SemVer? other)
    {
        if (other is null)
        {
            return 1;
        }
        var c = (Major, Minor, Patch).CompareTo((other.Major, other.Minor, other.Patch));
        if (c != 0)
        {
            return c;
        }
        return (Prerelease, other.Prerelease) switch
        {
            (null, null) => 0,
            (null, _) => 1,
            (_, null) => -1,
            var (a, b) => ComparePrerelease(a, b),
        };
    }

    public static bool operator >(SemVer a, SemVer b) => a.CompareTo(b) > 0;

    public static bool operator <(SemVer a, SemVer b) => a.CompareTo(b) < 0;

    public static bool operator >=(SemVer a, SemVer b) => a.CompareTo(b) >= 0;

    public static bool operator <=(SemVer a, SemVer b) => a.CompareTo(b) <= 0;

    public override string ToString() => Prerelease is null ? $"{Major}.{Minor}.{Patch}" : $"{Major}.{Minor}.{Patch}-{Prerelease}";

    private static bool IsNumber(string s) => s.Length > 0 && s.All(char.IsAsciiDigit) && (s.Length == 1 || s[0] != '0');

    // SemVer §11: dot-separated identifiers; numeric ones compare numerically and sort before alphanumeric ones; a
    // longer list wins when all shared identifiers are equal (so nightly.20261207.2 > nightly.20261207).
    private static int ComparePrerelease(string a, string b)
    {
        var x = a.Split('.');
        var y = b.Split('.');
        for (var i = 0; i < Math.Min(x.Length, y.Length); i++)
        {
            var xNum = x[i].All(char.IsAsciiDigit);
            var yNum = y[i].All(char.IsAsciiDigit);
            var c = (xNum, yNum) switch
            {
                (true, true) => x[i].Length != y[i].Length ? x[i].Length.CompareTo(y[i].Length) : string.CompareOrdinal(x[i], y[i]),
                (true, false) => -1,
                (false, true) => 1,
                _ => string.CompareOrdinal(x[i], y[i]),
            };
            if (c != 0)
            {
                return c;
            }
        }
        return x.Length.CompareTo(y.Length);
    }
}

internal enum Bump
{
    Patch,
    Minor,
    Major,
}
