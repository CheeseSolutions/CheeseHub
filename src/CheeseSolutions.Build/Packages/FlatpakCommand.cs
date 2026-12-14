using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace CheeseSolutions.Build.Packages;

/// <summary>
/// <c>cheese flatpak check|build|publish</c> (ADR 0021): the signed Flatpak repository served by
/// <c>CheeseSolutions/flatpak</c>. Each app's release tarball, repackaged by its own
/// <c>packaging/flatpak/&lt;app-id&gt;.yml.in</c> (from the app's default branch), filled with the release's version and
/// checksums.
/// <list type="bullet">
/// <item><c>check</c>: as <c>cheese packages check</c>, against the Flatpak site's <c>state.json</c>.</item>
/// <item><c>build --arch</c>: <c>flatpak-builder</c> for one architecture into an OSTree repo (runs on that architecture).</item>
/// <item><c>publish</c>: merges the per-architecture repos (no <c>.Debug</c> refs), signs every commit and the
/// summary, and writes the site: <c>repo/</c>, <c>.flatpakrepo</c>, one <c>.flatpakref</c> per app, the public key,
/// <c>state.json</c>, <c>index.html</c>.</item>
/// </list>
/// Signing goes through gpg-agent (flatpak uses gpgme): the caller presets the key's passphrase.
/// </summary>
internal sealed partial class FlatpakCommand(string root, TextWriter output, TextWriter log, IProcessRunner runner, Func<string, string?> environment)
{
    public const string DefaultSite = "https://cheesesolutions.github.io/flatpak";
    public const string Branch = "stable";
    public const string RemoteName = "cheesesolutions";
    public const string FlathubRepoFile = "https://dl.flathub.org/repo/flathub.flatpakrepo";

    /// <summary>Flatpak architecture → the RID suffix of the release tarball.</summary>
    public static readonly IReadOnlyDictionary<string, string> Architectures = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["x86_64"] = "x64",
        ["aarch64"] = "arm64",
    };

    private PackagesCommand Packages => new(root, output, log, runner, environment);

    /// <summary>As <c>cheese packages check</c>, counting only the apps that have a Flatpak template.</summary>
    public bool Check(string? fleet, string site)
    {
        var releases = Buildable(fleet);
        var live = Packages.LiveState(site);
        var changed = live is null || !PackagesCommand.SameState(live, PackagesCommand.State(releases));
        output.WriteLine($"changed={(changed ? "true" : "false")}");
        output.WriteLine("tags=" + string.Join(' ', releases.Select(r => $"{r.App}@{r.Tag}")));
        output.WriteLine("reason=" + (live is null ? "the live site has no state.json" : changed ? "a newer release" : "the site is current"));
        return changed;
    }

    /// <summary>The apps with a stable release, an app id and a Flatpak template.</summary>
    private List<PackagesCommand.Release> Buildable(string? fleet) =>
        [.. Packages.Releases(fleet).Where(r => r.AppId is not null && Template(r) is not null)];

    /// <summary>Builds every app that has a template into the OSTree repo <paramref name="repoDir"/> for one architecture.</summary>
    public void Build(string? fleet, string arch, string repoDir)
    {
        if (!Architectures.ContainsKey(arch))
        {
            throw new CommandException($"unknown architecture {arch}: use {string.Join(" or ", Architectures.Keys)}.");
        }
        Require("gh", "flatpak-builder");
        var repo = Path.GetFullPath(repoDir, root);
        var work = Path.Combine(Path.GetTempPath(), $"cheese-flatpak-{Guid.NewGuid():N}");
        Directory.CreateDirectory(work);
        try
        {
            var built = 0;
            foreach (var release in Packages.Releases(fleet))
            {
                if (release.AppId is null)
                {
                    output.WriteLine($"{release.App}: no appId in fleet.json, skipped");
                    continue;
                }
                var template = Template(release);
                if (template is null)
                {
                    output.WriteLine($"{release.App}: no packaging/flatpak/{release.AppId}.yml.in on its default branch, skipped");
                    continue;
                }
                var manifest = Path.Combine(work, release.AppId + ".yml");
                File.WriteAllText(manifest, Fill(template, release.Tag, ReleaseInfo(release)));
                Run(work, "flatpak-builder", "--arch", arch, "--default-branch", Branch, "--force-clean", "--disable-rofiles-fuse",
                    "--install-deps-from=flathub", "--user", "--state-dir", Path.Combine(work, ".state"), "--repo", repo,
                    Path.Combine(work, "build-" + release.AppId), manifest);
                output.WriteLine($"{release.App} {release.Tag}: built for {arch}");
                built++;
            }
            if (built == 0)
            {
                throw new CommandException("no app could be built (none has a Flatpak template and a stable release).");
            }
        }
        finally
        {
            Directory.Delete(work, recursive: true);
        }
    }

    /// <summary>Merges <paramref name="repos"/> into <c>&lt;out&gt;/repo</c>, signs it and writes the site files.</summary>
    public void Publish(string? fleet, string site, string key, IReadOnlyList<string> repos, string outDir)
    {
        Require("gh", "flatpak", "ostree", "gpg");
        site = site.TrimEnd('/');
        var outPath = Path.GetFullPath(outDir, root);
        if (Directory.Exists(outPath) && Directory.EnumerateFileSystemEntries(outPath).Any())
        {
            throw new CommandException($"{outPath} is not empty.");
        }
        var repo = Path.Combine(outPath, "repo");
        Directory.CreateDirectory(repo);
        Run(outPath, "ostree", "init", "--mode=archive-z2", $"--repo={repo}");

        var appRefs = new List<string>();
        foreach (var source in repos.Select(r => Path.GetFullPath(r, root)))
        {
            var refs = CaptureIn(outPath, "ostree", "refs", $"--repo={source}")
                .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(IsShipped)
                .ToList();
            if (refs.Count > 0)
            {
                Run(outPath, "ostree", ["pull-local", $"--repo={repo}", source, .. refs]);
                appRefs.AddRange(refs);
            }
        }
        if (appRefs.Count == 0)
        {
            throw new CommandException("the repos hold no app.");
        }

        foreach (var appRef in appRefs.Order(StringComparer.Ordinal))
        {
            var (id, arch) = RefParts(appRef);
            Run(outPath, "flatpak", "build-sign", repo, id, Branch, $"--arch={arch}", $"--gpg-sign={key}");
        }
        Run(outPath, "flatpak", "build-update-repo", "--title=CheeseSolutions", $"--default-branch={Branch}",
            "--prune", "--prune-depth=0", $"--gpg-sign={key}", repo);

        Run(outPath, "gpg", "--batch", "--yes", "--armor", "--output", PackagesCommand.KeyFile, "--export", key);
        var binaryKey = Path.Combine(outPath, ".key.gpg");
        Run(outPath, "gpg", "--batch", "--yes", "--output", binaryKey, "--export", key);
        var gpgKey = Convert.ToBase64String(File.ReadAllBytes(binaryKey));
        File.Delete(binaryKey);

        var releases = Buildable(fleet).Where(r => appRefs.Any(a => RefParts(a).Id == r.AppId)).ToList();
        File.WriteAllText(Path.Combine(outPath, RemoteName + ".flatpakrepo"), RepoFile(site, gpgKey));
        foreach (var release in releases)
        {
            File.WriteAllText(Path.Combine(outPath, release.AppId + ".flatpakref"), RefFile(site, release, gpgKey));
        }
        File.WriteAllText(Path.Combine(outPath, PackagesCommand.StateFile), PackagesCommand.State(releases).ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");
        File.WriteAllText(Path.Combine(outPath, "index.html"), IndexPage(site, releases));
        output.WriteLine($"Site written to {outPath}: {appRefs.Count} app build(s), {releases.Count} app(s).");
    }

    /// <summary>App refs only: no runtimes, no .Debug/.Locale/.Sources extensions.</summary>
    public static bool IsShipped(string flatpakRef)
    {
        if (!flatpakRef.StartsWith("app/", StringComparison.Ordinal))
        {
            return false;
        }
        return !RefParts(flatpakRef).Id.EndsWith(".Debug", StringComparison.Ordinal)
            && !RefParts(flatpakRef).Id.EndsWith(".Locale", StringComparison.Ordinal)
            && !RefParts(flatpakRef).Id.EndsWith(".Sources", StringComparison.Ordinal);
    }

    /// <summary>(id, arch) from <c>app/&lt;id&gt;/&lt;arch&gt;/&lt;branch&gt;</c>.</summary>
    public static (string Id, string Arch) RefParts(string flatpakRef)
    {
        var parts = flatpakRef.Split('/');
        if (parts.Length != 4)
        {
            throw new CommandException($"unexpected ref {flatpakRef}.");
        }
        return (parts[1], parts[2]);
    }

    /// <summary>The template with @VERSION@, @DATE@ and @SHA256_LINUX_X64/ARM64@ filled; any other token is an error.</summary>
    public static string Fill(string template, string tag, (string Date, IReadOnlyDictionary<string, string> Sha256) info)
    {
        var text = template.Replace("@VERSION@", tag.TrimStart('v'), StringComparison.Ordinal)
            .Replace("@DATE@", info.Date, StringComparison.Ordinal);
        foreach (var (rid, sha) in info.Sha256)
        {
            text = text.Replace($"@SHA256_LINUX_{rid.ToUpperInvariant()}@", sha, StringComparison.Ordinal);
        }
        var left = Token().Match(text);
        if (left.Success)
        {
            throw new CommandException($"the Flatpak template still has {left.Value} after filling it for {tag}.");
        }
        return text;
    }

    public static string RepoFile(string site, string gpgKey) => $"""
        [Flatpak Repo]
        Title=CheeseSolutions
        Url={site}/repo/
        Homepage={site}/
        Comment=The CheeseSolutions apps
        Description=Signed Flatpak builds of the CheeseSolutions apps (https://github.com/CheeseSolutions).
        GPGKey={gpgKey}
        DefaultBranch={Branch}

        """;

    public static string RefFile(string site, PackagesCommand.Release release, string gpgKey) => $"""
        [Flatpak Ref]
        Title={release.App}
        Name={release.AppId}
        Branch={Branch}
        Url={site}/repo/
        SuggestRemoteName={RemoteName}
        Homepage=https://github.com/{release.Repo}
        IsRuntime=false
        GPGKey={gpgKey}
        RuntimeRepo={FlathubRepoFile}

        """;

    public static string IndexPage(string site, IReadOnlyList<PackagesCommand.Release> releases)
    {
        static string H(string s) => System.Net.WebUtility.HtmlEncode(s);
        var rows = new StringBuilder();
        foreach (var r in releases)
        {
            rows.Append(CultureInfo.InvariantCulture, $"<tr><td><a href=\"https://github.com/{H(r.Repo)}\">{H(r.App)}</a></td><td>{H(r.Tag)}</td><td><code>flatpak install --user {H(site)}/{H(r.AppId!)}.flatpakref</code></td></tr>\n");
        }
        var first = releases.Count > 0 ? releases[0].AppId! : "io.github.CheeseSolutions.<App>";
        return $$"""
            <!DOCTYPE html>
            <html lang="en">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>CheeseSolutions Flatpak repository</title>
            <style>
            body { font: 16px/1.5 system-ui, sans-serif; max-width: 60rem; margin: 2rem auto; padding: 0 1rem; color: #18181b; background: #fafafa; }
            pre { background: #f4f4f5; border: 1px solid #e4e4e7; padding: .75rem; overflow-x: auto; border-radius: 6px; }
            code { font-family: ui-monospace, monospace; font-size: .9em; }
            table { border-collapse: collapse; } td, th { padding: .25rem 1rem .25rem 0; text-align: left; vertical-align: top; }
            @media (prefers-color-scheme: dark) { body { color: #e4e4e7; background: #18181b; } pre { background: #27272a; border-color: #3f3f46; } a { color: #93c5fd; } }
            </style>
            </head>
            <body>
            <h1>CheeseSolutions Flatpak repository</h1>
            <p>Signed Flatpak builds of the <a href="https://github.com/CheeseSolutions">CheeseSolutions</a> apps, x86_64 and aarch64, updated with <code>flatpak update</code>. The runtime comes from Flathub, which Flatpak adds for you if needed.</p>
            <table><tr><th>App</th><th>Version</th><th>Install</th></tr>
            {{rows}}</table>
            <h2>Or add the repository once</h2>
            <pre><code>flatpak remote-add --user --if-not-exists {{RemoteName}} {{H(site)}}/{{RemoteName}}.flatpakrepo
            flatpak install --user {{RemoteName}} {{H(first)}}</code></pre>
            <p>Signing key: <a href="{{PackagesCommand.KeyFile}}"><code>{{PackagesCommand.KeyFile}}</code></a> (the same key as the <a href="https://cheesesolutions.github.io/packages/">apt/dnf repository</a>).</p>
            <p>Built by <a href="https://github.com/CheeseSolutions/flatpak">CheeseSolutions/flatpak</a>.</p>
            </body>
            </html>

            """;
    }

    /// <summary>The app's template on its default branch, or null when it has none.</summary>
    private string? Template(PackagesCommand.Release release)
    {
        var (exit, text) = runner.Capture(new ProcessSpec("gh",
            ["api", $"repos/{release.Repo}/contents/packaging/flatpak/{release.AppId}.yml.in", "-H", "Accept: application/vnd.github.raw"], root));
        return exit == 0 ? text : null;
    }

    /// <summary>The release's date and the SHA-256 of its distro tarballs (x64, arm64), from GitHub's asset digests.</summary>
    private (string Date, IReadOnlyDictionary<string, string> Sha256) ReleaseInfo(PackagesCommand.Release release)
    {
        var json = JsonNode.Parse(CaptureIn(root, "gh", "api", $"repos/{release.Repo}/releases/tags/{release.Tag}"))
            ?? throw new CommandException($"no release {release.Tag} in {release.Repo}.");
        var date = (json["published_at"]?.GetValue<string>() ?? "")[..Math.Min(10, (json["published_at"]?.GetValue<string>() ?? "").Length)];
        var sha = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var asset in json["assets"]?.AsArray() ?? [])
        {
            var name = asset?["name"]?.GetValue<string>() ?? "";
            var digest = asset?["digest"]?.GetValue<string>();
            foreach (var rid in Architectures.Values)
            {
                if (name.EndsWith($"-linux-{rid}.tar.gz", StringComparison.Ordinal) && digest?.StartsWith("sha256:", StringComparison.Ordinal) == true)
                {
                    sha[rid] = digest["sha256:".Length..];
                }
            }
        }
        return (date, sha);
    }

    [GeneratedRegex("@[A-Z0-9_]+@")]
    private static partial Regex Token();

    private void Require(params string[] tools)
    {
        foreach (var tool in tools)
        {
            if (runner.Find(tool) is null)
            {
                throw new CommandException($"{tool} is not on PATH.");
            }
        }
    }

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
