using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using CheeseSolutions.Build.Packages;
using CheeseSolutions.Theme;

namespace CheeseSolutions.Build.Site;

/// <summary>
/// <c>cheese site build</c>: the suite's download page (cheesesolutions.github.io). One static page: every app of
/// fleet.json that is not on hold, with its newest stable release and the install options of each platform, best
/// first. A small script picks the visitor's platform and architecture; without it every platform shows.
/// </summary>
internal sealed partial class SiteCommand(string root, TextWriter output, IProcessRunner runner)
{
    public const string DefaultUrl = "https://cheesesolutions.github.io";

    /// <summary>One file to download; <paramref name="Format"/> groups the files of one option into rows (.deb, .rpm).</summary>
    public sealed record Download(string Label, string Arch, string Url, long Size = 0, string? Format = null);

    /// <summary>
    /// One install option: a command to copy, downloads per architecture, or a link. <paramref name="UpdateCommand"/> is
    /// for a channel whose install command does not update an installed app (winget, brew and yay do).
    /// </summary>
    public sealed record Option(string Title, string? Note, string? Command, IReadOnlyList<Download> Downloads, string? Link = null, string? LinkText = null,
        string? UpdateCommand = null);

    public sealed record App(string Name, string Repo, string Summary, string Accent, string Tag, string Date, string? Icon,
        IReadOnlyDictionary<string, IReadOnlyList<Option>> Platforms);

    public static readonly string[] PlatformOrder = ["windows", "macos", "linux"];

    public void Build(string? fleet, string outDir)
    {
        var outPath = Path.GetFullPath(outDir, root);
        if (Directory.Exists(outPath) && Directory.EnumerateFileSystemEntries(outPath).Any())
        {
            throw new CommandException($"{outPath} is not empty.");
        }
        Directory.CreateDirectory(outPath);
        var json = fleet is null
            ? Capture("api", $"repos/{PackagesCommand.DefaultFleet}/contents/fleet.json", "-H", "Accept: application/vnd.github.raw")
            : File.ReadAllText(Path.GetFullPath(fleet, root));

        var apps = new List<App>();
        foreach (var entry in JsonNode.Parse(json)?["apps"]?.AsArray() ?? throw new CommandException("fleet.json has no apps."))
        {
            if (entry?["status"]?.GetValue<string>() == "on-hold")
            {
                continue;
            }
            var app = Gather(entry!);
            if (app is not null)
            {
                apps.Add(app);
                output.WriteLine($"{app.Name} {app.Tag}: {string.Join(", ", app.Platforms.Keys)}");
            }
        }
        if (apps.Count == 0)
        {
            throw new CommandException("no app has a stable release.");
        }
        File.WriteAllText(Path.Combine(outPath, "index.html"), Page(apps, DateTimeOffset.UtcNow));
        File.WriteAllText(Path.Combine(outPath, ".nojekyll"), "");
        output.WriteLine($"Site written to {outPath}: {apps.Count} app(s).");
    }

    private App? Gather(JsonNode entry)
    {
        var name = entry["name"]?.GetValue<string>() ?? throw new CommandException("an app in fleet.json has no name.");
        var repo = new Uri(entry["repo"]?.GetValue<string>() ?? throw new CommandException($"{name} has no repo.")).AbsolutePath.Trim('/');
        var (exit, text) = runner.Capture(new ProcessSpec("gh", ["api", $"repos/{repo}/releases/latest"], root));
        if (exit != 0)
        {
            output.WriteLine($"{name}: no stable release, skipped");
            return null;
        }
        var release = JsonNode.Parse(text)!;
        var tag = release["tag_name"]!.GetValue<string>();
        var date = release["published_at"]?.GetValue<string>() ?? "";
        var assets = (release["assets"]?.AsArray() ?? [])
            .Select(a => (Name: a?["name"]?.GetValue<string>() ?? "", Url: a?["browser_download_url"]?.GetValue<string>() ?? "",
                Size: a?["size"]?.GetValue<long>() ?? 0))
            .Where(a => a.Name.Length > 0)
            .ToList();
        // The live channels are the default branch's: a channel goes live after the release it ships.
        var channels = Channels(Raw(repo, null, "cheese.json"), name, path => Raw(repo, null, path) is not null);
        var icon = IconPath(Raw(repo, tag, "README.md")) is { } path ? $"https://raw.githubusercontent.com/{repo}/{tag}/{path}" : null;
        return new App(name, repo, entry["summary"]?.GetValue<string>() ?? "", entry["accent"]?.GetValue<string>() ?? "amber",
            tag, date.Length >= 10 ? date[..10] : date, icon, Options(name, repo, channels, assets));
    }

    /// <summary>The install options per platform, best first, from the release's assets and the app's live channels.</summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<Option>> Options(string app, string repo,
        IReadOnlyDictionary<string, string> channels, IReadOnlyList<(string Name, string Url, long Size)> assets)
    {
        List<Download> Find(params (string Arch, string Suffix)[] wanted) =>
            [.. wanted.SelectMany(w => assets.Where(a => a.Name.EndsWith(w.Suffix, StringComparison.OrdinalIgnoreCase))
                .Take(1).Select(a => new Download(ArchLabel(w.Arch, w.Suffix.Contains("-osx-", StringComparison.Ordinal)), w.Arch, a.Url, a.Size)))];

        var result = new Dictionary<string, IReadOnlyList<Option>>(StringComparer.Ordinal);

        var windows = new List<Option>();
        var setup = Find(("x64", "-win-x64-Setup.exe"), ("arm64", "-win-arm64-Setup.exe"));
        if (channels.TryGetValue("winget", out var winget))
        {
            windows.Add(new Option("winget", "Updates with winget upgrade, and from inside the app.", $"winget install {winget}", []));
        }
        if (setup.Count > 0)
        {
            windows.Add(new Option("Installer", "Per user, no admin. Updates itself.", null, setup));
        }
        if (Find(("x64", "-win-x64-Portable.zip"), ("arm64", "-win-arm64-Portable.zip")) is { Count: > 0 } winZip)
        {
            windows.Add(new Option("Portable zip", "Unpack and run. Updates itself.", null, winZip));
        }

        var mac = new List<Option>();
        if (channels.TryGetValue("homebrew", out var cask))
        {
            mac.Add(new Option("Homebrew", null, $"brew install --cask {cask}", []));
        }
        if (Find(("arm64", "-osx-arm64.dmg"), ("x64", "-osx-x64.dmg")) is { Count: > 0 } dmg)
        {
            mac.Add(new Option("Disk image", "Not notarized yet: the first launch needs System Settings → Privacy & Security → Open Anyway.", null, dmg));
        }
        if (Find(("arm64", "-osx-arm64-Setup.pkg"), ("x64", "-osx-x64-Setup.pkg")) is { Count: > 0 } pkg)
        {
            mac.Add(new Option("Installer package", null, null, pkg));
        }
        if (Find(("arm64", "-osx-arm64-Portable.zip"), ("x64", "-osx-x64-Portable.zip")) is { Count: > 0 } macZip)
        {
            mac.Add(new Option("Portable zip", null, null, macZip));
        }

        var linux = new List<Option>();
        if (channels.TryGetValue("flatpak", out var flatpak))
        {
            linux.Add(new Option("Flatpak", "Works on every distribution.",
                $"flatpak install --user {FlatpakCommand.DefaultSite}/{flatpak}.flatpakref", [],
                $"{FlatpakCommand.DefaultSite}/{flatpak}.flatpakref", "Open in your software centre",
                $"flatpak update {flatpak}"));
        }
        else if (channels.TryGetValue("flathub", out var flathub))
        {
            linux.Add(new Option("Flathub", null, $"flatpak install flathub {flathub}", [], UpdateCommand: $"flatpak update {flathub}"));
        }
        if (Find(("x64", "-linux-x64.AppImage"), ("arm64", "-linux-arm64.AppImage")) is { Count: > 0 } appImage)
        {
            linux.Add(new Option("AppImage", "Make it executable and run it. Updates itself.", null, appImage));
        }
        if (channels.ContainsKey("apt"))
        {
            linux.Add(new Option("apt / dnf repository", "Debian, Ubuntu, Fedora and friends. Your package manager updates it.", null, [],
                PackagesCommand.DefaultSite + "/", "Set up the repository"));
        }
        if (channels.TryGetValue("aur", out var aur))
        {
            linux.Add(new Option("AUR", "Arch Linux.", $"yay -S {aur}", []));
        }
        var packages = Find(("x64", "_amd64.deb"), ("arm64", "_arm64.deb"))
            .Select(d => d with { Format = ".deb" })
            .Concat(Find(("x64", ".x86_64.rpm"), ("arm64", ".aarch64.rpm")).Select(d => d with { Format = ".rpm" }))
            .Concat(Find(("x64", "-linux-x64.tar.gz"), ("arm64", "-linux-arm64.tar.gz")).Select(d => d with { Format = ".tar.gz" }))
            .ToList();
        if (packages.Count > 0)
        {
            linux.Add(new Option("Packages and archives", "Tell you when a new version is out.", null, packages));
        }

        foreach (var (platform, list) in new[] { ("windows", windows), ("macos", mac), ("linux", linux) })
        {
            if (list.Count > 0)
            {
                result[platform] = list;
            }
        }
        return result;
    }

    /// <summary>What a visitor calls the architecture: Apple silicon and Intel on macOS.</summary>
    public static string ArchLabel(string arch, bool mac = false) => (arch, mac) switch
    {
        ("arm64", true) => "Apple silicon",
        ("x64", true) => "Intel",
        ("arm64", false) => "ARM64",
        _ => arch,
    };

    /// <summary>A download size as a visitor reads it: decimal units, one decimal below 10 MB (null when unknown).</summary>
    public static string? SizeText(long bytes) => bytes switch
    {
        <= 0 => null,
        < 999_500 => string.Create(CultureInfo.InvariantCulture, $"{Math.Max(1, Math.Round(bytes / 1e3))} kB"),
        < 9_950_000 => string.Create(CultureInfo.InvariantCulture, $"{bytes / 1e6:0.0} MB"),
        < 1_000_000_000 => string.Create(CultureInfo.InvariantCulture, $"{Math.Round(bytes / 1e6)} MB"),
        _ => string.Create(CultureInfo.InvariantCulture, $"{bytes / 1e9:0.0} GB"),
    };

    /// <summary>The live channels of an app's cheese.json, defaults included (empty when there is none or it cannot be read).</summary>
    public static IReadOnlyDictionary<string, string> Channels(string? cheeseJson, string appName, Func<string, bool> exists) =>
        cheeseJson is not null && CheeseJson.Parse(cheeseJson) is { } manifest
            ? manifest.LiveChannels(appName, exists)
            : new Dictionary<string, string>();

    /// <summary>The repo-relative path of the README's first image (the app icon, docs/standards/readme.md).</summary>
    public static string? IconPath(string? readme) =>
        readme is not null && ImageSource().Match(readme) is { Success: true } m && !m.Groups[1].Value.Contains("://", StringComparison.Ordinal)
            ? m.Groups[1].Value.TrimStart('.', '/')
            : null;

    [GeneratedRegex("<img[^>]*\\ssrc=\"([^\"]+)\"")]
    private static partial Regex ImageSource();

    private string? Raw(string repo, string? tag, string path)
    {
        var (exit, text) = runner.Capture(new ProcessSpec("gh", ["api", $"repos/{repo}/contents/{path}" + (tag is null ? "" : $"?ref={tag}"), "-H", "Accept: application/vnd.github.raw"], root));
        return exit == 0 ? text : null;
    }

    private string Capture(params string[] args)
    {
        var spec = new ProcessSpec("gh", args, root);
        var (exit, text) = runner.Capture(spec);
        if (exit != 0)
        {
            throw new CommandException($"{spec} failed.");
        }
        return text;
    }

    private static string H(string s) => WebUtility.HtmlEncode(s);

    /// <summary>The fleet.json accent as a suite accent (amber, the brand, when unknown).</summary>
    public static SuiteAccent AccentOf(string accent) =>
        Enum.TryParse<SuiteAccent>(accent, ignoreCase: true, out var a) && Enum.IsDefined(a) ? a : SuiteAccent.Amber;

    /// <summary>
    /// The theme as CSS (docs/standards/theming.md: "CSS for the website"): one block of custom properties per variant,
    /// from CheeseSolutions.Theme. Without a choice (no script, or "system") the media queries pick the variant; a
    /// choice sets <c>data-theme</c> on the root.
    /// </summary>
    public static string ThemeCss()
    {
        static string Vars(PaletteVariant v)
        {
            var p = Tokens.For(v);
            var sb = new StringBuilder();
            sb.Append(CultureInfo.InvariantCulture, $"--bg:{p.Background.ToHex()};--surface:{p.Surface.ToHex()};--raised:{p.Raised.ToHex()};--hover:{p.Hover.ToHex()};");
            sb.Append(CultureInfo.InvariantCulture, $"--line:{p.Border.ToHex()};--line-strong:{p.BorderStrong.ToHex()};--fg:{p.Text.ToHex()};--muted:{p.TextMuted.ToHex()};--faint:{p.TextFaint.ToHex()};");
            sb.Append(CultureInfo.InvariantCulture, $"--on-accent:{p.AccentForeground.ToHex()};--brand:{Tokens.Accent(SuiteAccent.Amber, v).ToHex()};color-scheme:{(v == PaletteVariant.Light ? "light" : "dark")};");
            foreach (var a in Enum.GetValues<SuiteAccent>())
            {
                var name = a.ToString().ToLowerInvariant();
                sb.Append(CultureInfo.InvariantCulture, $"--{name}:{Tokens.Accent(a, v).ToHex()};--{name}-soft:{Tokens.AccentSoft(a, v).ToHex()};--{name}-medium:{Tokens.AccentMedium(a, v).ToHex()};");
            }
            return sb.ToString();
        }
        var css = new StringBuilder();
        css.Append(CultureInfo.InvariantCulture, $":root{{{Vars(PaletteVariant.Dark)}}}\n");
        css.Append(CultureInfo.InvariantCulture, $"@media (prefers-color-scheme: light){{:root:not([data-theme]){{{Vars(PaletteVariant.Light)}}}}}\n");
        css.Append(CultureInfo.InvariantCulture, $"@media (prefers-contrast: more){{:root:not([data-theme]){{{Vars(PaletteVariant.HighContrast)}}}}}\n");
        foreach (var (v, name) in new[] { (PaletteVariant.Dark, "dark"), (PaletteVariant.Light, "light"), (PaletteVariant.HighContrast, "high-contrast") })
        {
            css.Append(CultureInfo.InvariantCulture, $":root[data-theme={name}]{{{Vars(v)}}}\n");
        }
        foreach (var a in Enum.GetValues<SuiteAccent>())
        {
            var name = a.ToString().ToLowerInvariant();
            css.Append(CultureInfo.InvariantCulture, $".accent-{name}{{--accent:var(--{name});--accent-soft:var(--{name}-soft);--accent-medium:var(--{name}-medium)}}\n");
        }
        return css.ToString();
    }

    public static string Page(IReadOnlyList<App> apps, DateTimeOffset generated)
    {
        var cards = new StringBuilder();
        foreach (var app in apps)
        {
            cards.Append(Card(app));
        }
        var tabs = string.Concat(PlatformOrder.Select(p =>
            $"<button type=\"button\" role=\"tab\" data-os=\"{p}\" aria-selected=\"false\">{PlatformName(p)}</button>"));
        return Template
            .Replace("{{TABS}}", tabs, StringComparison.Ordinal)
            .Replace("{{CARDS}}", cards.ToString(), StringComparison.Ordinal)
            .Replace("{{THEME}}", ThemeCss(), StringComparison.Ordinal)
            .Replace("{{GENERATED}}", generated.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    public static string PlatformName(string platform) => platform switch
    {
        "windows" => "Windows",
        "macos" => "macOS",
        _ => "Linux",
    };

    private static string Card(App app)
    {
        var sb = new StringBuilder();
        var url = $"https://github.com/{app.Repo}";
        sb.Append(CultureInfo.InvariantCulture, $"<article class=\"app accent-{AccentOf(app.Accent).ToString().ToLowerInvariant()}\">\n<header>");
        if (app.Icon is not null)
        {
            sb.Append(CultureInfo.InvariantCulture, $"<img class=\"icon\" src=\"{H(app.Icon)}\" alt=\"\" width=\"72\" height=\"72\">");
        }
        sb.Append(CultureInfo.InvariantCulture, $"<div><h2>{H(app.Name)}</h2><p class=\"summary\">{H(app.Summary)}</p>");
        sb.Append(CultureInfo.InvariantCulture, $"<p class=\"meta\"><a href=\"{H(url)}/releases/tag/{H(app.Tag)}\">{H(app.Tag)}</a> · {H(app.Date)} · <a href=\"{H(url)}\">Source</a></p></div></header>\n");
        foreach (var platform in PlatformOrder)
        {
            sb.Append(CultureInfo.InvariantCulture, $"<section class=\"platform\" data-os=\"{platform}\"><h3>{PlatformName(platform)}</h3>");
            if (!app.Platforms.TryGetValue(platform, out var options))
            {
                sb.Append(CultureInfo.InvariantCulture, $"<p class=\"none\">Not available for {PlatformName(platform)} yet.</p></section>\n");
                continue;
            }
            sb.Append("<ol>");
            for (var i = 0; i < options.Count; i++)
            {
                sb.Append(OptionHtml(options[i], i == 0));
            }
            sb.Append("</ol></section>\n");
        }
        sb.Append("</article>\n");
        return sb.ToString();
    }

    private static string OptionHtml(Option o, bool best)
    {
        var sb = new StringBuilder();
        sb.Append(best ? "<li class=\"best\">" : "<li>");
        sb.Append(CultureInfo.InvariantCulture, $"<div class=\"title\">{H(o.Title)}{(best ? "<span class=\"badge\">Recommended</span>" : "")}</div>");
        if (o.Note is not null)
        {
            sb.Append(CultureInfo.InvariantCulture, $"<p class=\"note\">{H(o.Note)}</p>");
        }
        if (o.Command is not null)
        {
            CommandHtml(sb, o.Command, o.UpdateCommand is null ? null : "Install");
        }
        if (o.UpdateCommand is not null)
        {
            CommandHtml(sb, o.UpdateCommand, "Update");
        }
        if (o.Downloads.Any(d => d.Format is not null))
        {
            MatrixHtml(sb, o.Downloads);
        }
        else if (o.Downloads.Count > 0)
        {
            DownloadsHtml(sb, o.Downloads);
        }
        if (o.Link is not null)
        {
            sb.Append(CultureInfo.InvariantCulture, $"<a class=\"link\" href=\"{H(o.Link)}\">{H(o.LinkText ?? o.Link)} →</a>");
        }
        sb.Append("</li>");
        return sb.ToString();
    }

    /// <summary>A command with its copy button; the label tells an install command from an update command.</summary>
    private static void CommandHtml(StringBuilder sb, string command, string? label)
    {
        sb.Append("<div class=\"cmd\">");
        if (label is not null)
        {
            sb.Append(CultureInfo.InvariantCulture, $"<span class=\"verb\">{H(label)}</span>");
        }
        sb.Append(CultureInfo.InvariantCulture, $"<code>{H(command)}</code><button type=\"button\" class=\"copy\" data-copy=\"{H(command)}\">Copy</button></div>");
    }

    /// <summary>Files in several formats: a row per format, a column per architecture, the size as the link.</summary>
    private static void MatrixHtml(StringBuilder sb, IReadOnlyList<Download> downloads)
    {
        var arches = downloads.Select(d => (d.Arch, d.Label)).Distinct().ToList();
        sb.Append("<table class=\"matrix\"><thead><tr><td></td>");
        foreach (var (_, label) in arches)
        {
            sb.Append(CultureInfo.InvariantCulture, $"<th scope=\"col\">{H(label)}</th>");
        }
        sb.Append("</tr></thead><tbody>");
        foreach (var group in downloads.GroupBy(d => d.Format ?? ""))
        {
            sb.Append(CultureInfo.InvariantCulture, $"<tr><th scope=\"row\">{H(group.Key)}</th>");
            foreach (var (arch, label) in arches)
            {
                if (group.FirstOrDefault(d => d.Arch == arch) is { } d)
                {
                    var name = $"{d.Format} {label}";
                    var size = SizeText(d.Size);
                    sb.Append(CultureInfo.InvariantCulture, $"<td><a class=\"dl\" data-arch=\"{d.Arch}\" href=\"{H(d.Url)}\" aria-label=\"{H(name)}{(size is null ? "" : ", " + size)}\"");
                    sb.Append(size is null ? $">Download</a></td>" : string.Create(CultureInfo.InvariantCulture, $" title=\"{H(name)}: {d.Size:N0} bytes\">{size}</a></td>"));
                }
                else
                {
                    sb.Append("<td class=\"none\">–</td>");
                }
            }
            sb.Append("</tr>");
        }
        sb.Append("</tbody></table>");
    }

    private static void DownloadsHtml(StringBuilder sb, IReadOnlyList<Download> downloads)
    {
        sb.Append("<div class=\"downloads\">");
        foreach (var d in downloads)
        {
            var size = SizeText(d.Size);
            var title = size is null ? "" : string.Create(CultureInfo.InvariantCulture, $" title=\"{H(d.Label)}: {d.Size:N0} bytes\"");
            sb.Append(CultureInfo.InvariantCulture, $"<a class=\"dl\" data-arch=\"{d.Arch}\" href=\"{H(d.Url)}\"{title}>{H(d.Label)}");
            sb.Append(size is null ? "</a>" : $"<span class=\"size\">{size}</span></a>");
        }
        sb.Append("</div>");
    }

    private const string Template = """
        <!DOCTYPE html>
        <html lang="en">
        <head>
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width, initial-scale=1">
        <title>CheeseSolutions: free desktop apps</title>
        <meta name="description" content="Free, open-source desktop apps for Windows, macOS and Linux.">
        <link rel="icon" href="data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 32 32'%3E%3Cpath d='M3 22 L29 10 L29 26 L3 26Z' fill='%23fccc41' stroke='%23e88a01' stroke-width='2' stroke-linejoin='round'/%3E%3Ccircle cx='20' cy='19' r='2.6' fill='%23f69d04'/%3E%3Ccircle cx='12' cy='23' r='1.6' fill='%23f69d04'/%3E%3C/svg%3E">
        <style>
        {{THEME}}
        * { box-sizing: border-box; }
        body { margin: 0; font: 16px/1.55 Inter, system-ui, -apple-system, "Segoe UI", sans-serif; background: var(--bg); color: var(--fg); }
        a { color: inherit; }
        main, .top, footer { max-width: 60rem; margin: 0 auto; padding: 0 1.25rem; }
        .top { display: flex; align-items: center; gap: .6rem; padding-top: 2.5rem; }
        .top .theme { margin-left: auto; }
        select { font: inherit; font-size: .875rem; color: var(--fg); background: var(--surface); border: 1px solid var(--line-strong); border-radius: 8px; padding: .3rem .5rem; }
        .top svg { width: 2.2rem; height: 2.2rem; }
        .top strong { font-size: 1.25rem; letter-spacing: -.01em; }
        .hero { padding: 2rem 0 1.5rem; }
        .hero h1 { font-size: clamp(1.8rem, 4vw, 2.6rem); line-height: 1.15; letter-spacing: -.02em; margin: 0 0 .5rem; }
        .hero p { color: var(--muted); margin: 0; max-width: 40rem; }
        .picker { display: flex; flex-wrap: wrap; align-items: center; gap: .75rem; margin: 1.5rem 0 2rem; }
        .picker span { color: var(--muted); font-size: .95rem; }
        [role=tablist] { display: inline-flex; background: var(--surface); border: 1px solid var(--line); border-radius: 999px; padding: 3px; }
        [role=tab] { font: inherit; font-size: .95rem; border: 0; background: none; color: var(--muted); padding: .35rem 1rem; border-radius: 999px; cursor: pointer; }
        [role=tab][aria-selected=true] { background: var(--raised); color: var(--fg); box-shadow: 0 0 0 1px var(--line-strong); }
        [role=tab]:hover { color: var(--fg); }
        :focus-visible { outline: 2px solid var(--brand); outline-offset: 2px; }
        .apps { display: grid; gap: 1.25rem; padding-bottom: 3rem; }
        .app { background: var(--surface); border: 1px solid var(--line); border-top: 4px solid var(--accent); border-radius: 14px; padding: 1.4rem 1.5rem; }
        .app header { display: flex; gap: 1.1rem; align-items: center; margin-bottom: 1rem; }
        .icon { width: 72px; height: 72px; flex: none; }
        h2 { margin: 0; font-size: 1.4rem; letter-spacing: -.01em; }
        .summary { margin: .1rem 0 .2rem; }
        .meta { margin: 0; font-size: .875rem; color: var(--muted); }
        .meta a { color: var(--muted); }
        h3 { font-size: .8rem; text-transform: uppercase; letter-spacing: .06em; color: var(--muted); margin: 1rem 0 .5rem; }
        .js h3 { display: none; }
        .js .platform { display: none; }
        .js .platform.shown { display: block; }
        ol { list-style: none; margin: 0; padding: 0; display: grid; grid-template-columns: repeat(auto-fit, minmax(16rem, 1fr)); gap: .75rem; }
        li { background: var(--raised); border: 1px solid var(--line); border-radius: 10px; padding: .85rem 1rem; display: flex; flex-direction: column; gap: .45rem; }
        li.best { grid-column: 1 / -1; border-color: var(--accent); background: linear-gradient(var(--accent-soft), var(--accent-soft)), var(--raised); }
        .title { font-weight: 600; display: flex; align-items: center; gap: .5rem; }
        .badge { font-size: .72rem; font-weight: 600; color: var(--on-accent); background: var(--accent); border-radius: 999px; padding: .05rem .55rem; }
        .note { margin: 0; font-size: .875rem; color: var(--muted); }
        .cmd { display: flex; align-items: center; gap: .5rem; background: var(--bg); border: 1px solid var(--line); border-radius: 8px; padding: .35rem .4rem .35rem .7rem; }
        .cmd code { flex: 1; font: .85rem/1.4 "Cascadia Mono", "JetBrains Mono", Consolas, Menlo, "DejaVu Sans Mono", ui-monospace, monospace; overflow-x: auto; white-space: nowrap; }
        .verb { flex: none; width: 3.6rem; font-size: .78rem; font-weight: 600; color: var(--muted); }
        .copy { font: inherit; font-size: .8rem; border: 1px solid var(--line-strong); background: var(--raised); color: var(--fg); border-radius: 6px; padding: .2rem .6rem; cursor: pointer; }
        .downloads { display: flex; flex-wrap: wrap; gap: .45rem; }
        .matrix { border-collapse: separate; border-spacing: .45rem .4rem; margin: -.4rem -.45rem; }
        .matrix th { font-size: .78rem; font-weight: 600; color: var(--muted); text-align: left; }
        .matrix thead th { padding: 0 .1rem; }
        .matrix tbody th { font: .82rem/1 "Cascadia Mono", "JetBrains Mono", Consolas, Menlo, "DejaVu Sans Mono", ui-monospace, monospace; padding-right: .3rem; white-space: nowrap; }
        .matrix .dl { display: block; padding: .3rem .7rem; font-size: .85rem; font-variant-numeric: tabular-nums; text-align: left; white-space: nowrap; }
        .matrix .dl::before { content: "↓ "; color: var(--muted); }
        .dl { display: inline-flex; align-items: baseline; gap: .55rem; text-decoration: none; font-size: .9rem; border: 1px solid var(--line-strong); border-radius: 8px; padding: .35rem .8rem; }
        .size { font-size: .78rem; color: var(--muted); font-variant-numeric: tabular-nums; white-space: nowrap; }
        .size::before { content: ""; display: inline-block; width: 1px; height: .8em; margin-right: .55rem; background: var(--line-strong); vertical-align: -.05em; }
        .dl:hover, .copy:hover { border-color: var(--accent); background: var(--hover); }
        li.best .dl.match { background: var(--accent); border-color: var(--accent); color: var(--on-accent); font-weight: 600; }
        li.best .dl.match .size { color: inherit; opacity: .8; font-weight: 500; }
        li.best .dl.match .size::before { background: currentColor; opacity: .5; }
        .link { font-size: .9rem; color: var(--accent); text-decoration: none; font-weight: 600; }
        .none { color: var(--muted); margin: 0; }
        .sr { position: absolute; width: 1px; height: 1px; overflow: hidden; clip: rect(0 0 0 0); }
        footer { color: var(--muted); font-size: .85rem; padding-bottom: 3rem; }
        footer a { color: var(--muted); }
        </style>
        <script>try { const t = localStorage.getItem('theme'); if (t && t !== 'system') document.documentElement.dataset.theme = t; } catch { }</script>
        </head>
        <body>
        <div class="top">
        <svg viewBox="0 0 32 32" aria-hidden="true"><path d="M3 22 L29 10 L29 26 L3 26Z" fill="#fccc41" stroke="#e88a01" stroke-width="2" stroke-linejoin="round"/><path d="M3 22 L29 10" stroke="#bd6b01" stroke-width="2"/><circle cx="20" cy="19" r="2.6" fill="#f69d04"/><circle cx="12" cy="23" r="1.6" fill="#f69d04"/><circle cx="25" cy="23.5" r="1.3" fill="#f69d04"/></svg>
        <strong>CheeseSolutions</strong>
        <label class="theme" hidden><span class="sr">Theme</span><select id="theme" aria-label="Theme"><option value="system">System theme</option><option value="light">Light</option><option value="dark">Dark</option><option value="high-contrast">High contrast</option></select></label>
        </div>
        <main>
        <section class="hero">
        <h1>Free desktop apps that stay out of your way.</h1>
        <p>Open source, native on Windows, macOS and Linux, and kept up to date.</p>
        </section>
        <div class="picker" hidden><span>Showing installs for</span><div role="tablist" aria-label="Platform">{{TABS}}</div><span id="detected">(your system)</span></div>
        <div class="apps">
        {{CARDS}}</div>
        </main>
        <footer>
        <p>Every app is free software on <a href="https://github.com/CheeseSolutions">GitHub</a>. Linux repositories: <a href="https://cheesesolutions.github.io/flatpak/">Flatpak</a>, <a href="https://cheesesolutions.github.io/packages/">apt/dnf</a>. Updated {{GENERATED}}.</p>
        </footer>
        <script>
        (async () => {
          const doc = document.documentElement;
          doc.classList.add('js');
          const ua = navigator.userAgent;
          const uad = navigator.userAgentData;
          const plat = (uad && uad.platform) || navigator.platform || '';
          let os = /win/i.test(plat) || /Windows/.test(ua) ? 'windows'
                 : /mac/i.test(plat) || /Mac OS X/.test(ua) ? 'macos'
                 : /linux|x11|cros/i.test(plat + ua) ? 'linux' : null;
          if (/iPhone|iPad|Android/.test(ua)) os = null;
          let arch = null;
          try {
            if (uad && uad.getHighEntropyValues) {
              const v = await uad.getHighEntropyValues(['architecture', 'bitness']);
              arch = v.architecture === 'arm' ? 'arm64' : v.architecture === 'x86' ? 'x64' : null;
            }
          } catch { }
          if (!arch) arch = /aarch64|arm64/i.test(ua) ? 'arm64' : os === 'macos' ? 'arm64' : 'x64';
          const picker = document.querySelector('.picker');
          const note = document.getElementById('detected');
          const tabs = [...document.querySelectorAll('[role=tab]')];
          const show = (which, detected) => {
            tabs.forEach(t => t.setAttribute('aria-selected', String(t.dataset.os === which)));
            document.querySelectorAll('.platform').forEach(p => p.classList.toggle('shown', p.dataset.os === which));
            note.style.visibility = detected ? 'visible' : 'hidden';
            document.querySelectorAll('.dl').forEach(a => a.classList.toggle('match', a.dataset.arch === arch && which === os));
          };
          tabs.forEach(t => t.addEventListener('click', () => show(t.dataset.os, t.dataset.os === os)));
          picker.hidden = false;
          const theme = document.getElementById('theme');
          try { theme.value = localStorage.getItem('theme') || 'system'; } catch { }
          theme.addEventListener('change', () => {
            if (theme.value === 'system') delete doc.dataset.theme; else doc.dataset.theme = theme.value;
            try { localStorage.setItem('theme', theme.value); } catch { }
          });
          theme.parentElement.hidden = false;
          show(os || 'windows', !!os);
          document.querySelectorAll('.copy').forEach(b => b.addEventListener('click', async () => {
            try { await navigator.clipboard.writeText(b.dataset.copy); b.textContent = 'Copied'; setTimeout(() => b.textContent = 'Copy', 1500); } catch { }
          }));
        })();
        </script>
        </body>
        </html>

        """;
}
