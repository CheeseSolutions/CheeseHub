using System.Text.Json;
using System.Text.Json.Nodes;
using CheeseSolutions.Build.Doctor;

namespace CheeseSolutions.Build.Fleet;

/// <summary>One app of fleet.json: its name, owner/repo on GitHub and its clone's full path.</summary>
internal sealed record FleetApp(string Name, string Slug, string Path);

/// <summary>
/// <c>cheese fleet clone|status|run|pr</c> (ADR 0023): one action across every app of the hub's <c>fleet.json</c>
/// (apps <c>on-hold</c> left out; <c>--app</c> narrows it). Git runs as the caller; GitHub calls go through the
/// GitHub CLI (<c>gh</c>), so the caller's own login and sign-off are used and nothing here holds a token.
/// <c>pr</c> never merges.
/// </summary>
internal sealed class FleetCommand(string hubRoot, TextWriter output, IProcessRunner runner)
{
    public const string Remote = "origin";

    /// <summary>The apps to act on: fleet.json's, minus on-hold ones, narrowed to <paramref name="only"/> when given.</summary>
    public static IReadOnlyList<FleetApp> Apps(string hubRoot, string? fleetFile, IReadOnlyCollection<string> only)
    {
        var file = Path.GetFullPath(fleetFile ?? "fleet.json", hubRoot);
        if (!File.Exists(file))
        {
            throw new CommandException($"no fleet.json at {file}: run cheese fleet in the CheeseHub repo, or pass --fleet.");
        }
        JsonNode? root;
        try
        {
            root = JsonNode.Parse(File.ReadAllText(file));
        }
        catch (JsonException e)
        {
            throw new CommandException($"{file} is not JSON: {e.Message}");
        }
        var apps = new List<FleetApp>();
        var folder = Path.GetDirectoryName(file)!;
        foreach (var app in root?["apps"]?.AsArray() ?? throw new CommandException($"{file} has no apps."))
        {
            var name = app?["name"]?.GetValue<string>() ?? throw new CommandException("an app in fleet.json has no name.");
            if (app["status"]?.GetValue<string>() == "on-hold" && !only.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }
            var url = app["repo"]?.GetValue<string>() ?? throw new CommandException($"{name} has no repo in fleet.json.");
            var local = app["localPath"]?.GetValue<string>() ?? throw new CommandException($"{name} has no localPath in fleet.json.");
            var slug = url.Replace("https://github.com/", "", StringComparison.Ordinal).TrimEnd('/');
            apps.Add(new(name, slug, Path.GetFullPath(local, folder)));
        }
        var unknown = only.Where(o => !apps.Any(a => string.Equals(a.Name, o, StringComparison.OrdinalIgnoreCase))).ToList();
        if (unknown.Count > 0)
        {
            throw new CommandException($"not in fleet.json: {string.Join(", ", unknown)} (known: {string.Join(", ", apps.Select(a => a.Name))}).");
        }
        return only.Count == 0 ? apps : [.. apps.Where(a => only.Contains(a.Name, StringComparer.OrdinalIgnoreCase))];
    }

    /// <summary>Clones every app that has no folder yet. False when a clone failed.</summary>
    public bool Clone(IReadOnlyList<FleetApp> apps)
    {
        var ok = true;
        foreach (var app in apps)
        {
            if (Directory.Exists(app.Path))
            {
                output.WriteLine($"{app.Name}: present at {app.Path}");
                continue;
            }
            var exit = runner.Run(new("gh", ["repo", "clone", app.Slug, app.Path], hubRoot));
            output.WriteLine(exit == 0 ? $"{app.Name}: cloned to {app.Path}" : $"{app.Name}: gh repo clone failed (exit {exit})");
            ok &= exit == 0;
        }
        return ok;
    }

    /// <summary>One line per app: branch, clean or dirty, ahead/behind its upstream, hub pins, open PRs.</summary>
    public void Status(IReadOnlyList<FleetApp> apps, bool fetch, bool prs)
    {
        foreach (var app in apps)
        {
            if (!Directory.Exists(Path.Combine(app.Path, ".git")))
            {
                output.WriteLine($"{app.Name}: not cloned ({app.Path}); run cheese fleet clone");
                continue;
            }
            var git = new Git(app.Path);
            if (fetch)
            {
                git.Run("fetch", "-q", Remote);
            }
            var branch = git.Run("rev-parse", "--abbrev-ref", "HEAD").Trim();
            var changed = git.Lines("status", "--porcelain").Count();
            var parts = new List<string> { branch, changed == 0 ? "clean" : $"{changed} changed" };
            parts.Add(Tracking(git));
            parts.Add(Pins(app.Path));
            if (prs)
            {
                parts.Add(OpenPrs(app.Slug));
            }
            output.WriteLine($"{app.Name}: {string.Join(" | ", parts)}");
        }
    }

    /// <summary>Runs the command in each cloned app's folder. False when it failed (or the app is not cloned) anywhere.</summary>
    public bool Run(IReadOnlyList<FleetApp> apps, IReadOnlyList<string> command)
    {
        var failed = new List<string>();
        foreach (var app in apps)
        {
            output.WriteLine($"== {app.Name} ({app.Path})");
            output.Flush();
            if (!Directory.Exists(app.Path))
            {
                output.WriteLine("not cloned; run cheese fleet clone");
                failed.Add(app.Name);
                continue;
            }
            var exit = runner.Run(new(command[0], [.. command.Skip(1)], app.Path));
            if (exit != 0)
            {
                output.WriteLine($"exit {exit}");
                failed.Add(app.Name);
            }
        }
        output.WriteLine(failed.Count == 0 ? $"Done in {apps.Count} app(s)." : $"Failed in: {string.Join(", ", failed)}.");
        return failed.Count == 0;
    }

    /// <summary>
    /// In each app with uncommitted changes on <paramref name="baseBranch"/>: a new branch, one signed-off commit of the
    /// changes to tracked files and of the untracked files <paramref name="include"/> names (a path or a folder above
    /// it), a push to origin and a PR. An app with any other untracked file is skipped: a stray file (a key, a local
    /// nuget.config) must never ride along. The clone goes back to the base branch. Never merges. False when it failed
    /// anywhere.
    /// </summary>
    public bool Pr(IReadOnlyList<FleetApp> apps, string branch, string title, string? bodyFile, string baseBranch, IReadOnlyList<string> trailers,
        IReadOnlyList<string>? include = null)
    {
        var body = bodyFile is null ? "" : File.ReadAllText(Path.GetFullPath(bodyFile, hubRoot));
        var failed = new List<string>();
        foreach (var app in apps)
        {
            if (!Directory.Exists(Path.Combine(app.Path, ".git")))
            {
                output.WriteLine($"{app.Name}: not cloned; skipped");
                failed.Add(app.Name);
                continue;
            }
            var git = new Git(app.Path);
            if (!git.Lines("status", "--porcelain").Any())
            {
                output.WriteLine($"{app.Name}: no changes; skipped");
                continue;
            }
            var current = git.Run("rev-parse", "--abbrev-ref", "HEAD").Trim();
            if (current != baseBranch)
            {
                output.WriteLine($"{app.Name}: on branch {current}, not {baseBranch}; skipped (switch to {baseBranch} with the changes, or commit them yourself)");
                failed.Add(app.Name);
                continue;
            }
            var untracked = git.Lines("ls-files", "--others", "--exclude-standard").ToList();
            var named = include?.Select(p => p.Replace('\\', '/').TrimEnd('/')).Where(p => p.Length > 0).ToList() ?? [];
            bool Named(string file) => named.Any(p => file == p || file.StartsWith(p + "/", StringComparison.Ordinal));
            if (untracked.Where(f => !Named(f)).ToList() is { Count: > 0 } stray)
            {
                output.WriteLine($"{app.Name}: untracked {string.Join(", ", stray)}; skipped (add them with --include, or remove them)");
                failed.Add(app.Name);
                continue;
            }
            if (git.Lines("branch", "--list", branch).Any())
            {
                output.WriteLine($"{app.Name}: branch {branch} exists already; skipped");
                failed.Add(app.Name);
                continue;
            }
            try
            {
                git.Run("switch", "-q", "-c", branch);
                git.Run("add", "-u");
                if (untracked.Count > 0)
                {
                    git.Run(["add", "--", .. untracked]);
                }
                List<string> commit = ["commit", "-q", "-s", "-m", title];
                if (body.Length > 0)
                {
                    commit.AddRange(["-m", body.Trim()]);
                }
                foreach (var trailer in trailers)
                {
                    commit.AddRange(["--trailer", trailer]);
                }
                git.Run([.. commit]);
                git.Run("push", "-q", "-u", Remote, branch);
                git.Run("switch", "-q", baseBranch);
            }
            catch (CommandException e)
            {
                output.WriteLine($"{app.Name}: {e.Message}");
                failed.Add(app.Name);
                continue;
            }
            var (exit, url) = runner.Capture(new("gh", ["pr", "create", "-R", app.Slug, "--base", baseBranch, "--head", branch, "--title", title, "--body", body], app.Path));
            if (exit != 0)
            {
                output.WriteLine($"{app.Name}: branch {branch} pushed, but gh pr create failed (exit {exit})");
                failed.Add(app.Name);
                continue;
            }
            output.WriteLine($"{app.Name}: {url.Trim()}");
        }
        if (failed.Count > 0)
        {
            output.WriteLine($"Failed or skipped in: {string.Join(", ", failed)}.");
        }
        return failed.Count == 0;
    }

    private static string Tracking(Git git)
    {
        try
        {
            var counts = git.Run("rev-list", "--left-right", "--count", "HEAD...@{upstream}").Split((char[])['\t', ' '], StringSplitOptions.RemoveEmptyEntries);
            return $"ahead {counts[0].Trim()}, behind {counts[1].Trim()}";
        }
        catch (CommandException)
        {
            return "no upstream";
        }
    }

    private static string Pins(string path)
    {
        var versions = Checks.HubPins(new Repo(path)).Select(p => p.Version).Distinct(StringComparer.Ordinal).ToList();
        return versions.Count switch
        {
            0 => "no hub pins",
            1 => "hub " + versions[0],
            _ => "hub MIXED " + string.Join("/", versions),
        };
    }

    private string OpenPrs(string slug)
    {
        var (exit, json) = runner.Capture(new("gh", ["pr", "list", "-R", slug, "--state", "open", "--json", "number,title"], hubRoot));
        if (exit != 0)
        {
            return "PRs: (gh failed)";
        }
        var list = JsonNode.Parse(json)?.AsArray() ?? [];
        return list.Count == 0
            ? "no open PRs"
            : $"{list.Count} open PR(s): " + string.Join(", ", list.Select(p => $"#{p?["number"]} {p?["title"]}"));
    }
}
