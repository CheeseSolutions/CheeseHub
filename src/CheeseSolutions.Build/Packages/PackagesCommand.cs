using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace CheeseSolutions.Build.Packages;

/// <summary>
/// <c>cheese packages check|build</c> (ADR 0020): the signed apt/dnf repository served by <c>CheeseSolutions/packages</c>.
/// <list type="bullet">
/// <item><c>check</c>: the newest stable release of every app in <c>fleet.json</c> (not on hold) against the live
/// site's <c>state.json</c>; prints <c>changed=true|false</c> for <c>$GITHUB_OUTPUT</c>.</item>
/// <item><c>build</c>: downloads those releases' <c>.deb</c>/<c>.rpm</c> files and writes the whole site: apt
/// (<c>apt-ftparchive</c>, <c>InRelease</c> + <c>Release.gpg</c>), rpm (<c>rpmsign</c>, <c>createrepo_c</c> per
/// architecture, <c>repomd.xml.asc</c>), the public key, the dnf <c>.repo</c> file, <c>state.json</c> and an index page.</item>
/// </list>
/// GitHub is reached through <c>gh</c> (<c>GH_TOKEN</c> in CI), the live site through <c>curl</c>. The key must be in
/// the gpg keyring; its passphrase, if any, comes from <c>PACKAGES_GPG_PASSPHRASE</c>.
/// </summary>
internal sealed class PackagesCommand(string root, TextWriter output, TextWriter log, IProcessRunner runner, Func<string, string?> environment)
{
    public const string DefaultSite = "https://cheesesolutions.github.io/packages";
    public const string DefaultFleet = "CheeseSolutions/CheeseHub";
    public const string PassphraseVariable = "PACKAGES_GPG_PASSPHRASE";
    public const string KeyFile = "cheesesolutions.asc";
    public const string RepoFile = "cheesesolutions.repo";
    public const string StateFile = "state.json";

    /// <summary>Debian architecture → rpm architecture: the two the apps ship (packaging-distribution.md).</summary>
    public static readonly IReadOnlyDictionary<string, string> Architectures = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["amd64"] = "x86_64",
        ["arm64"] = "aarch64",
    };

    /// <summary>An app with its newest stable release.</summary>
    public sealed record Release(string App, string Repo, string Tag, string? AppId = null);

    /// <summary>Prints changed=, and the tags; true when the site must be rebuilt.</summary>
    public bool Check(string? fleet, string site)
    {
        var releases = Releases(fleet);
        var live = LiveState(site);
        var current = State(releases);
        var changed = live is null || !SameState(live, current);
        output.WriteLine($"changed={(changed ? "true" : "false")}");
        output.WriteLine("tags=" + string.Join(' ', releases.Select(r => $"{r.App}@{r.Tag}")));
        output.WriteLine("reason=" + (live is null ? "the live site has no state.json" : changed ? "a newer release" : "the site is current"));
        return changed;
    }

    public void Build(string? fleet, string site, string key, string outDir)
    {
        foreach (var tool in new[] { "gh", "apt-ftparchive", "createrepo_c", "rpmsign", "gpg" })
        {
            if (runner.Find(tool) is null)
            {
                throw new CommandException($"{tool} is not on PATH (apt-utils, createrepo-c, rpm, gnupg and gh are needed).");
            }
        }
        var outPath = Path.GetFullPath(outDir, root);
        if (Directory.Exists(outPath) && Directory.EnumerateFileSystemEntries(outPath).Any())
        {
            throw new CommandException($"{outPath} is not empty.");
        }
        site = site.TrimEnd('/');
        var releases = Releases(fleet);
        if (releases.Count == 0)
        {
            throw new CommandException("no app has a stable release.");
        }

        var download = Path.Combine(Path.GetTempPath(), $"cheese-packages-{Guid.NewGuid():N}");
        var passphrase = environment(PassphraseVariable);
        string? passFile = null;
        try
        {
            if (!string.IsNullOrEmpty(passphrase))
            {
                passFile = Path.Combine(download, "passphrase");
                Directory.CreateDirectory(download);
                File.WriteAllText(passFile, passphrase);
                if (!OperatingSystem.IsWindows())
                {
                    File.SetUnixFileMode(passFile, UnixFileMode.UserRead | UnixFileMode.UserWrite);
                }
            }
            var gpg = GpgArgs(key, passFile);

            var debs = new List<string>();
            var rpms = new List<string>();
            foreach (var release in releases)
            {
                var dir = Path.Combine(download, release.App);
                Run(root, "gh", "release", "download", release.Tag, "--repo", release.Repo, "--pattern", "*.deb", "--pattern", "*.rpm", "--dir", dir);
                var files = Directory.Exists(dir) ? Directory.GetFiles(dir).Order(StringComparer.Ordinal).ToList() : [];
                debs.AddRange(files.Where(f => f.EndsWith(".deb", StringComparison.Ordinal)));
                rpms.AddRange(files.Where(f => f.EndsWith(".rpm", StringComparison.Ordinal)));
                output.WriteLine($"{release.App} {release.Tag}: {files.Count} package(s)");
            }

            Directory.CreateDirectory(outPath);
            Apt(outPath, debs, gpg);
            Rpm(outPath, rpms, key, gpg, passFile);

            Run(outPath, "gpg", [.. gpg, "--armor", "--output", KeyFile, "--export", key]);
            File.WriteAllText(Path.Combine(outPath, RepoFile), DnfRepoFile(site));
            File.WriteAllText(Path.Combine(outPath, StateFile), State(releases).ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");
            File.WriteAllText(Path.Combine(outPath, "index.html"), IndexPage(site, releases, Fingerprint(key)));
            output.WriteLine($"Site written to {outPath}: {debs.Count} deb, {rpms.Count} rpm.");
        }
        finally
        {
            if (Directory.Exists(download))
            {
                Directory.Delete(download, recursive: true);
            }
        }
    }

    /// <summary>The apps of fleet.json that are not on hold and have a stable release, with that release.</summary>
    public List<Release> Releases(string? fleet)
    {
        var releases = new List<Release>();
        foreach (var (app, repo, appId) in Apps(fleet))
        {
            var (exit, answer) = runner.Capture(new ProcessSpec("gh", ["api", $"repos/{repo}/releases/latest"], root));
            var tag = exit == 0 ? JsonNode.Parse(answer)?["tag_name"]?.GetValue<string>() : null;
            if (tag is null)
            {
                // To the log (stderr), not output: a check's stdout is copied to $GITHUB_OUTPUT as key=value lines.
                log.WriteLine($"{app}: no stable release, skipped");
                continue;
            }
            releases.Add(new Release(app, repo, tag, appId));
        }
        return releases;
    }

    /// <summary>The apps of <paramref name="fleet"/> (a local file, or the hub's through gh) that are not on hold.</summary>
    public List<(string App, string Repo, string? AppId)> Apps(string? fleet) =>
        [.. FleetApps(fleet is null
            ? Capture("gh", "api", $"repos/{DefaultFleet}/contents/fleet.json", "-H", "Accept: application/vnd.github.raw")
            : File.ReadAllText(Path.GetFullPath(fleet, root)))];

    /// <summary>(name, owner/repo, app id) of every app in fleet.json whose status is not on-hold.</summary>
    public static IEnumerable<(string App, string Repo, string? AppId)> FleetApps(string fleetJson)
    {
        var apps = JsonNode.Parse(fleetJson)?["apps"]?.AsArray() ?? throw new CommandException("fleet.json has no apps.");
        foreach (var app in apps)
        {
            if (app?["status"]?.GetValue<string>() == "on-hold")
            {
                continue;
            }
            var name = app?["name"]?.GetValue<string>() ?? throw new CommandException("an app in fleet.json has no name.");
            var url = app["repo"]?.GetValue<string>() ?? throw new CommandException($"{name} has no repo in fleet.json.");
            yield return (name, new Uri(url).AbsolutePath.Trim('/'), app["appId"]?.GetValue<string>());
        }
    }

    public static JsonObject State(IEnumerable<Release> releases) =>
        new() { ["apps"] = new JsonObject(releases.OrderBy(r => r.App, StringComparer.Ordinal).Select(r => KeyValuePair.Create(r.App, (JsonNode?)r.Tag))) };

    public static bool SameState(JsonNode live, JsonNode current) =>
        JsonNode.DeepEquals(live["apps"], current["apps"]);

    /// <summary>(package name, Debian architecture) from <c>name_version_arch.deb</c>.</summary>
    public static (string Name, string Arch) DebInfo(string file)
    {
        var parts = Path.GetFileNameWithoutExtension(file).Split('_');
        if (parts.Length != 3 || !Architectures.ContainsKey(parts[2]))
        {
            throw new CommandException($"{Path.GetFileName(file)}: expected name_version_arch.deb with arch amd64 or arm64.");
        }
        return (parts[0], parts[2]);
    }

    /// <summary>The rpm architecture from <c>name-version-release.arch.rpm</c>.</summary>
    public static string RpmArch(string file)
    {
        var arch = Path.GetExtension(Path.GetFileNameWithoutExtension(file)).TrimStart('.');
        if (!Architectures.Values.Contains(arch))
        {
            throw new CommandException($"{Path.GetFileName(file)}: expected an x86_64 or aarch64 rpm.");
        }
        return arch;
    }

    public static string DnfRepoFile(string site) => $"""
        [cheesesolutions]
        name=CheeseSolutions
        baseurl={site}/rpm/$basearch
        enabled=1
        gpgcheck=1
        repo_gpgcheck=1
        gpgkey={site}/{KeyFile}

        """;

    /// <summary>apt-ftparchive's Release fields (-o options).</summary>
    public static IEnumerable<string> ReleaseOptions() =>
    [
        "-o", "APT::FTPArchive::Release::Origin=CheeseSolutions",
        "-o", "APT::FTPArchive::Release::Label=CheeseSolutions",
        "-o", "APT::FTPArchive::Release::Suite=stable",
        "-o", "APT::FTPArchive::Release::Codename=stable",
        "-o", "APT::FTPArchive::Release::Architectures=" + string.Join(' ', Architectures.Keys),
        "-o", "APT::FTPArchive::Release::Components=main",
        "-o", "APT::FTPArchive::Release::Description=CheeseSolutions apps (https://github.com/CheeseSolutions)",
    ];

    private void Apt(string site, List<string> debs, string[] gpg)
    {
        var apt = Path.Combine(site, "apt");
        foreach (var deb in debs)
        {
            var (name, _) = DebInfo(deb);
            var pool = Path.Combine(apt, "pool", "main", name[..1], name);
            Directory.CreateDirectory(pool);
            File.Copy(deb, Path.Combine(pool, Path.GetFileName(deb)));
        }
        var dist = Path.Combine(apt, "dists", "stable");
        foreach (var arch in Architectures.Keys)
        {
            var binary = Path.Combine(dist, "main", $"binary-{arch}");
            Directory.CreateDirectory(binary);
            var packages = CaptureIn(apt, "apt-ftparchive", "--arch", arch, "packages", "pool");
            File.WriteAllText(Path.Combine(binary, "Packages"), packages);
            Gzip(Path.Combine(binary, "Packages"));
        }
        // Written outside dists/stable first: apt-ftparchive release would otherwise list a half-written Release.
        var release = CaptureIn(apt, "apt-ftparchive", [.. ReleaseOptions(), "release", "dists/stable"]);
        File.WriteAllText(Path.Combine(dist, "Release"), release);
        Run(dist, "gpg", [.. gpg, "--clearsign", "--output", "InRelease", "Release"]);
        Run(dist, "gpg", [.. gpg, "--armor", "--detach-sign", "--output", "Release.gpg", "Release"]);
    }

    private void Rpm(string site, List<string> rpms, string key, string[] gpg, string? passFile)
    {
        foreach (var group in rpms.GroupBy(RpmArch).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            var dir = Path.Combine(site, "rpm", group.Key);
            Directory.CreateDirectory(dir);
            var copies = group.Select(f =>
            {
                var copy = Path.Combine(dir, Path.GetFileName(f));
                File.Copy(f, copy);
                return Path.GetFileName(copy);
            }).ToList();
            var extra = "--batch" + (passFile is null ? "" : $" --pinentry-mode loopback --passphrase-file {passFile}");
            // %__gpg: Ubuntu's rpm macros name a gpg path that does not exist there (2026-12-11).
            var gpgPath = runner.Find("gpg") ?? "gpg";
            Run(dir, "rpmsign", ["--addsign", "--define", $"__gpg {gpgPath}", "--define", $"_gpg_name {key}", "--define", $"_gpg_sign_cmd_extra_args {extra}", .. copies]);
            Run(dir, "createrepo_c", "--quiet", ".");
            Run(Path.Combine(dir, "repodata"), "gpg", [.. gpg, "--armor", "--detach-sign", "--output", "repomd.xml.asc", "repomd.xml"]);
        }
    }

    private static string[] GpgArgs(string key, string? passFile) =>
        passFile is null
            ? ["--batch", "--yes", "--local-user", key]
            : ["--batch", "--yes", "--pinentry-mode", "loopback", "--passphrase-file", passFile, "--local-user", key];

    /// <summary>The key's fingerprint as gpg prints it, or the given id when gpg does not answer.</summary>
    private string Fingerprint(string key)
    {
        var (exit, colons) = runner.Capture(new ProcessSpec("gpg", ["--batch", "--with-colons", "--fingerprint", key], root));
        var fpr = exit == 0
            ? colons.Split('\n').FirstOrDefault(l => l.StartsWith("fpr:", StringComparison.Ordinal))?.Split(':')[9]
            : null;
        return string.IsNullOrEmpty(fpr) ? key : fpr;
    }

    internal JsonNode? LiveState(string site)
    {
        var (exit, json) = runner.Capture(new ProcessSpec("curl", ["-fsSL", $"{site.TrimEnd('/')}/{StateFile}"], root));
        if (exit != 0)
        {
            return null;
        }
        try
        {
            return JsonNode.Parse(json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static void Gzip(string file)
    {
        using var input = File.OpenRead(file);
        using var gz = new System.IO.Compression.GZipStream(File.Create(file + ".gz"), System.IO.Compression.CompressionLevel.SmallestSize);
        input.CopyTo(gz);
    }

    public static string IndexPage(string site, IReadOnlyList<Release> releases, string fingerprint)
    {
        static string H(string s) => System.Net.WebUtility.HtmlEncode(s);
        var first = releases[0].App.ToLowerInvariant();
        var rows = new StringBuilder();
        foreach (var r in releases)
        {
            rows.Append(CultureInfo.InvariantCulture, $"<tr><td><a href=\"https://github.com/{H(r.Repo)}\">{H(r.App)}</a></td><td><code>{H(r.App.ToLowerInvariant())}</code></td><td>{H(r.Tag)}</td></tr>\n");
        }
        return $$"""
            <!DOCTYPE html>
            <html lang="en">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>CheeseSolutions packages</title>
            <style>
            body { font: 16px/1.5 system-ui, sans-serif; max-width: 52rem; margin: 2rem auto; padding: 0 1rem; color: #18181b; background: #fafafa; }
            pre { background: #f4f4f5; border: 1px solid #e4e4e7; padding: .75rem; overflow-x: auto; border-radius: 6px; }
            code { font-family: ui-monospace, monospace; font-size: .9em; }
            table { border-collapse: collapse; } td, th { padding: .25rem 1rem .25rem 0; text-align: left; }
            @media (prefers-color-scheme: dark) { body { color: #e4e4e7; background: #18181b; } pre { background: #27272a; border-color: #3f3f46; } a { color: #93c5fd; } }
            </style>
            </head>
            <body>
            <h1>CheeseSolutions packages</h1>
            <p>Signed apt and dnf repositories for the <a href="https://github.com/CheeseSolutions">CheeseSolutions</a> apps, x86_64 and arm64. Each app's newest stable release; older versions are on its GitHub Releases page.</p>
            <table><tr><th>App</th><th>Package</th><th>Version</th></tr>
            {{rows}}</table>
            <h2>Debian, Ubuntu</h2>
            <pre><code>sudo install -d -m 0755 /etc/apt/keyrings
            curl -fsSL {{H(site)}}/{{KeyFile}} | sudo gpg --dearmor -o /etc/apt/keyrings/cheesesolutions.gpg
            echo "deb [signed-by=/etc/apt/keyrings/cheesesolutions.gpg] {{H(site)}}/apt stable main" | sudo tee /etc/apt/sources.list.d/cheesesolutions.list
            sudo apt update &amp;&amp; sudo apt install {{H(first)}}</code></pre>
            <h2>Fedora, RHEL</h2>
            <pre><code>sudo dnf config-manager addrepo --from-repofile={{H(site)}}/{{RepoFile}}
            sudo dnf install {{H(first)}}</code></pre>
            <h2>Signing key</h2>
            <p><a href="{{KeyFile}}"><code>{{KeyFile}}</code></a>, fingerprint <code>{{H(fingerprint)}}</code>.</p>
            <p>Built by <a href="https://github.com/CheeseSolutions/packages">CheeseSolutions/packages</a>.</p>
            </body>
            </html>

            """;
    }

    private string Capture(string program, params string[] args) => CaptureIn(root, program, args);

    private string CaptureIn(string dir, string program, params string[] args)
    {
        var spec = new ProcessSpec(program, args, dir);
        var (exit, text) = runner.Capture(spec);
        if (exit != 0)
        {
            throw new CommandException($"{spec} failed.");
        }
        return text;
    }

    private void Run(string dir, string program, params string[] args)
    {
        var spec = new ProcessSpec(program, args, dir);
        if (runner.Run(spec) != 0)
        {
            throw new CommandException($"{spec} failed.");
        }
    }
}
