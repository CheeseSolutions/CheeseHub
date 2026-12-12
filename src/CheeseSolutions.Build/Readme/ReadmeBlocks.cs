using System.ComponentModel;
using System.Text;
using System.Text.RegularExpressions;
using CheeseSolutions.Build.Doctor;

namespace CheeseSolutions.Build.Readme;

/// <summary>What the generated blocks depend on; every input is local (ADR 0014, platform boundary).</summary>
internal sealed record ReadmeInputs(string App, string Repo, IReadOnlyList<string> Rids, IReadOnlyDictionary<string, string> Channels, bool Released, bool Nightly)
{
    /// <summary>Reads the inputs of an app repo; null and a message when the app's name is not set.</summary>
    public static (ReadmeInputs? Inputs, string? Problem) For(Repo repo, CheeseJson manifest)
    {
        if (Checks.AppName(repo) is not { } app)
        {
            return (null, "the app's name is unknown: set CheeseAppName in Directory.Build.props.");
        }
        return (new ReadmeInputs(
            app,
            manifest.AppRepo ?? $"CheeseSolutions/{app}",
            manifest.Rids,
            manifest.LiveChannels(repo, app),
            HasStableTag(repo.Root),
            repo.Exists(".github/workflows/nightly.yml")), null);
    }

    /// <summary>A stable vX.Y.Z tag exists. Without a .git folder in the root (or without git) there is none.</summary>
    private static bool HasStableTag(string root)
    {
        if (!Directory.Exists(Path.Combine(root, ".git")) && !File.Exists(Path.Combine(root, ".git")))
        {
            return false;
        }
        try
        {
            return new Git(root).ReleaseTags().Any(t => t.IsStable);
        }
        catch (Exception e) when (e is CommandException or Win32Exception)
        {
            return false;
        }
    }
}

/// <summary>
/// The generated parts of an app README (docs/standards/readme.md): the inside of each <c>&lt;!-- cheese:NAME --&gt;</c>
/// … <c>&lt;!-- /cheese:NAME --&gt;</c> block. Text outside the blocks is the app's own and is never touched.
/// </summary>
internal static class ReadmeBlocks
{
    /// <summary>The blocks every README has, in the order they appear in the standard.</summary>
    public static readonly string[] Names = ["badges", "install", "footer"];

    /// <summary>The standard headings, in order; others may sit between them.</summary>
    public static readonly string[] Sections = ["Features", "Screenshots", "Install", "Updating", "Development", "Contributing", "License"];

    /// <summary>Install channels cheese.json → channels may name, with how the README shows them.</summary>
    public static readonly string[] ChannelNames = ["winget", "homebrew", "flatpak", "flathub", "aur", "apt"];

    private const string Hub = "https://github.com/CheeseSolutions/CheeseHub";

    /// <summary>The README with every block regenerated, the blocks whose content changed and the blocks it lacks.</summary>
    public static (string Text, IReadOnlyList<string> Changed, IReadOnlyList<string> Missing) Render(string readme, ReadmeInputs inputs)
    {
        var changed = new List<string>();
        var missing = new List<string>();
        foreach (var name in Names)
        {
            var match = Block(name).Match(readme);
            if (!match.Success)
            {
                missing.Add(name);
                continue;
            }
            var indent = match.Groups["indent"].Value;
            var body = string.Concat(Content(name, inputs).Select(line => line.Length == 0 ? "\n" : indent + line + "\n"));
            if (match.Groups["body"].Value != body)
            {
                changed.Add(name);
                readme = string.Concat(readme.AsSpan(0, match.Groups["body"].Index), body, readme.AsSpan(match.Groups["body"].Index + match.Groups["body"].Length));
            }
        }
        return (readme, changed, missing);
    }

    /// <summary>The standard headings that are missing or out of order.</summary>
    public static IReadOnlyList<string> SectionProblems(string readme)
    {
        var headings = readme.Split('\n').Where(l => l.StartsWith("## ", StringComparison.Ordinal)).Select(l => l[3..].Trim()).ToList();
        var problems = new List<string>();
        var at = 0;
        foreach (var section in Sections)
        {
            var found = headings.IndexOf(section, at);
            if (found < 0)
            {
                problems.Add(headings.Contains(section) ? $"{section} (out of order)" : section);
                continue;
            }
            at = found + 1;
        }
        return problems;
    }

    private static Regex Block(string name) =>
        new($@"^(?<indent>[ \t]*)<!-- cheese:{name} -->\n(?<body>(?:.*\n)*?)[ \t]*<!-- /cheese:{name} -->", RegexOptions.Multiline);

    private static IEnumerable<string> Content(string name, ReadmeInputs app) => name switch
    {
        "badges" => Badges(app),
        "install" => Install(app),
        "footer" => [$"[GPL-3.0-or-later](LICENSE). Part of the [CheeseHub]({Hub}) suite."],
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    private static IEnumerable<string> Badges(ReadmeInputs app)
    {
        var url = $"https://github.com/{app.Repo}";
        yield return $"[![CI](https://img.shields.io/github/actions/workflow/status/{app.Repo}/ci.yml?branch=main&label=CI)]({url}/actions/workflows/ci.yml)";
        if (app.Released)
        {
            yield return $"[![Latest release](https://img.shields.io/github/v/release/{app.Repo}?label=release)]({url}/releases/latest)";
        }
        if (app.Nightly)
        {
            yield return $"[![Nightly](https://img.shields.io/github/v/release/{app.Repo}?include_prereleases&label=nightly)]({url}/releases)";
        }
        yield return "[![License: GPL-3.0-or-later](https://img.shields.io/badge/license-GPL--3.0--or--later-blue)](LICENSE)";
        var platforms = Platforms(app.Rids);
        yield return $"![Platforms: {string.Join(" | ", platforms)}](https://img.shields.io/badge/platforms-{string.Join("%20%7C%20", platforms)}-lightgrey)";
    }

    private static IEnumerable<string> Install(ReadmeInputs app)
    {
        var url = $"https://github.com/{app.Repo}";
        var nightly = $"Nightly builds: the pre-releases on the [releases page]({url}/releases); a nightly install updates to newer nightlies.";
        if (!app.Released)
        {
            yield return "Not yet: there are no releases. Build from source (see [Development](#development)).";
            if (app.Nightly)
            {
                yield return "";
                yield return nightly;
            }
            yield break;
        }
        yield return $"**[Download the latest release]({url}/releases/latest)**";
        yield return "";
        yield return "| OS | Recommended | Also available |";
        yield return "|---|---|---|";
        var c = app.Channels;
        // The table lists Windows, macOS, Linux (docs/standards/readme.md); the badge names them Linux first.
        foreach (var platform in Platforms(app.Rids).OrderBy(p => p switch { "Windows" => 0, "macOS" => 1, _ => 2 }))
        {
            yield return platform switch
            {
                "Windows" => Row("Windows",
                    c.TryGetValue("winget", out var winget) ? $"`winget install {winget}` or Setup.exe (per user, no admin)" : "Setup.exe (per user, no admin)",
                    ["Portable zip"],
                    c.ContainsKey("winget") ? [] : ["winget"]),
                "macOS" => Row("macOS",
                    c.TryGetValue("homebrew", out var cask) ? $"`brew install --cask {cask}` or .dmg" : ".dmg",
                    [".pkg", "zip"],
                    c.ContainsKey("homebrew") ? [] : ["Homebrew"]),
                _ => Row("Linux",
                    LinuxRecommended(c),
                    [.. Linux(c), ".deb", ".rpm", "tar.gz"],
                    [.. new[] { ("flatpak", "Flatpak"), ("aur", "AUR"), ("apt", "the apt/dnf repo") }.Where(x => !c.ContainsKey(x.Item1)).Select(x => x.Item2)]),
            };
        }
        if (app.Nightly)
        {
            yield return "";
            yield return nightly;
        }
    }

    /// <summary>Our Flatpak repo (ADR 0021) first, then a Flathub listing, then the AppImage.</summary>
    private static string LinuxRecommended(IReadOnlyDictionary<string, string> c)
    {
        var flatpak = c.TryGetValue("flatpak", out var id) ? $"[Flatpak]({Packages.FlatpakCommand.DefaultSite}/{id}.flatpakref) (`{id}`)" : null;
        var flathub = c.TryGetValue("flathub", out var hub) ? $"Flathub `{hub}`" : null;
        return string.Join(" or ", new[] { flatpak, flathub, "AppImage" }.OfType<string>());
    }

    private static IEnumerable<string> Linux(IReadOnlyDictionary<string, string> channels)
    {
        if (channels.TryGetValue("apt", out var apt))
        {
            // The site has the setup steps for apt and dnf (ADR 0020).
            yield return $"[apt/dnf repo]({Packages.PackagesCommand.DefaultSite}/) (`{apt}`)";
        }
        if (channels.TryGetValue("aur", out var aur))
        {
            yield return $"AUR `{aur}`";
        }
    }

    private static string Row(string os, string recommended, IReadOnlyList<string> also, IReadOnlyList<string> notYet)
    {
        var text = new StringBuilder(string.Join(", ", also));
        if (notYet.Count > 0)
        {
            text.Append(". ").Append(notYet.Count == 1 ? notYet[0] : string.Join(", ", notYet.Take(notYet.Count - 1)) + " and " + notYet[^1]).Append(": not yet");
        }
        return $"| {os} | {recommended} | {text} |";
    }

    /// <summary>The OS names of the RIDs, in the order Linux, Windows, macOS.</summary>
    private static IReadOnlyList<string> Platforms(IReadOnlyList<string> rids) =>
        [.. new[] { ("linux-", "Linux"), ("win-", "Windows"), ("osx-", "macOS") }.Where(p => rids.Any(r => r.StartsWith(p.Item1, StringComparison.Ordinal))).Select(p => p.Item2)];
}
