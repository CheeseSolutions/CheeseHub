using System.Text.Json;
using System.Text.Json.Nodes;
using CheeseSolutions.Build.Doctor;

namespace CheeseSolutions.Build.GitHub;

/// <summary>
/// <c>cheese repo create|protect|check</c> (ADR 0019): the GitHub settings of docs/guides/repo-settings.md as code.
/// Everything goes through the GitHub CLI (<c>gh</c>), logged in as an org admin; nothing here stores a token.
/// <list type="bullet">
/// <item><c>create</c>: the local repo and its first signed-off commit if there is none, then (unless
/// <c>--local</c>) <c>CheeseSolutions/&lt;App&gt;</c>, private unless <c>--public</c>, with <c>main</c> pushed and
/// squash merge only + delete head branches (D14).</item>
/// <item><c>protect</c>: private vulnerability reporting (R29) and branch protection on <c>main</c> (D17), requiring
/// the jobs of the newest CI run on <c>main</c> that passed (minus <c>--exclude</c>) plus <c>dco</c>. Public repos only (GitHub Free).</item>
/// <item><c>check</c>: compares the live settings with the standard; exit 1 when one differs.</item>
/// </list>
/// </summary>
internal sealed class RepoCommand(string root, TextWriter output, IProcessRunner runner)
{
    /// <summary>The GitHub Actions app: a required check pinned to it cannot be reported by any other app.</summary>
    public const int ActionsAppId = 15368;

    /// <summary>The DCO check (managed dco.yml, ADR 0011): it runs on pull requests only, so no run on main shows it.</summary>
    public const string DcoCheck = "dco";

    private static readonly (string Key, bool Value)[] MergeSettings =
    [
        ("allow_squash_merge", true),
        ("allow_merge_commit", false),
        ("allow_rebase_merge", false),
        ("delete_branch_on_merge", true),
    ];

    /// <summary>owner/name: cheese.json's app.repo, else CheeseSolutions/&lt;CheeseAppName&gt;.</summary>
    public string Slug()
    {
        var repo = new Repo(root);
        var app = Checks.AppName(repo) ?? throw new CommandException("the app's name is unknown: set CheeseAppName in Directory.Build.props.");
        return CheeseJson.LoadOrThrow(root).AppRepo ?? $"CheeseSolutions/{app}";
    }

    public void Create(bool isPublic, bool localOnly)
    {
        var slug = Slug();
        if (!Directory.Exists(Path.Combine(root, ".git")))
        {
            Git("init", "-q", "-b", "main");
            Git("add", "-A");
            Git("commit", "-q", "-s", "-m", "Initial commit from dotnet new cheese-app");
        }
        if (localOnly)
        {
            output.WriteLine($"Local repo ready. Later: dotnet cheese repo create{(isPublic ? " --public" : "")} (creates {slug} on GitHub).");
            return;
        }
        RequireGh();
        Gh("repo", "create", slug, isPublic ? "--public" : "--private", "--source", ".", "--remote", "origin", "--push");
        GhApi(["-X", "PATCH", $"repos/{slug}", .. MergeSettings.SelectMany(s => new[] { "-F", $"{s.Key}={(s.Value ? "true" : "false")}" })]);
        output.WriteLine($"Created https://github.com/{slug} ({(isPublic ? "public" : "private")}): squash merge only, head branches deleted on merge.");
        output.WriteLine(isPublic
            ? "Next: once CI is green on main, run dotnet cheese repo protect."
            : "Next: when it goes public (gh repo edit --visibility public), and CI is green on main, run dotnet cheese repo protect.");
    }

    public void Protect(IReadOnlyCollection<string> exclude)
    {
        RequireGh();
        var slug = Slug();
        if (Api($"repos/{slug}")?["private"]?.GetValue<bool>() == true)
        {
            throw new CommandException($"{slug} is private: GitHub Free has no branch protection or private vulnerability reporting for private repos. Make it public first.");
        }
        var checks = RequiredChecks(slug, exclude);
        // Only when off: GitHub answers a PUT on a repo that already has it with an empty error (CheeseTest, 2026-12-10).
        if (Api($"repos/{slug}/private-vulnerability-reporting")?["enabled"]?.GetValue<bool>() != true)
        {
            GhApi("-X", "PUT", $"repos/{slug}/private-vulnerability-reporting");
        }
        var repo = Api($"repos/{slug}");
        if (SecretScanningProblems(repo).Any())
        {
            GhApi("-X", "PATCH", $"repos/{slug}", "-f", "security_and_analysis[secret_scanning][status]=enabled",
                "-f", "security_and_analysis[secret_scanning_push_protection][status]=enabled");
        }
        if (!Exists($"repos/{slug}/vulnerability-alerts"))
        {
            GhApi("-X", "PUT", $"repos/{slug}/vulnerability-alerts");
        }
        var file = Path.Combine(Path.GetTempPath(), $"cheese-protection-{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(file, Protection(checks).ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            GhApi("-X", "PUT", $"repos/{slug}/branches/main/protection", "--input", file);
        }
        finally
        {
            File.Delete(file);
        }
        output.WriteLine($"Protected main of {slug}; required checks (GitHub Actions):");
        foreach (var check in checks)
        {
            output.WriteLine("  " + check);
        }
    }

    /// <summary>True when every setting matches; each difference is printed.</summary>
    public bool Check()
    {
        RequireGh();
        var slug = Slug();
        var problems = new List<string>();
        var repo = Api($"repos/{slug}") ?? throw new CommandException($"{slug} was not found (or gh cannot see it).");
        foreach (var (key, value) in MergeSettings)
        {
            if (repo[key]?.GetValue<bool>() != value)
            {
                problems.Add($"{key} should be {(value ? "true" : "false")}");
            }
        }
        if (repo["private"]?.GetValue<bool>() == true)
        {
            output.WriteLine($"{slug} is private: branch protection and private vulnerability reporting come when it is public (cheese repo protect).");
        }
        else
        {
            if (Api($"repos/{slug}/private-vulnerability-reporting")?["enabled"]?.GetValue<bool>() != true)
            {
                problems.Add("private vulnerability reporting is off");
            }
            problems.AddRange(SecretScanningProblems(repo));
            if (!Exists($"repos/{slug}/vulnerability-alerts"))
            {
                problems.Add("Dependabot alerts are off");
            }
            problems.AddRange(Api($"repos/{slug}/branches/main/protection") is { } protection
                ? ProtectionProblems(protection)
                : ["main has no branch protection"]);
        }
        foreach (var problem in problems)
        {
            output.WriteLine($"  differs: {problem}");
        }
        output.WriteLine(problems.Count == 0 ? $"{slug}: settings match docs/guides/repo-settings.md." : $"{slug}: {problems.Count} setting(s) differ; see docs/guides/repo-settings.md.");
        return problems.Count == 0;
    }

    /// <summary>
    /// The checks to require: the jobs of the newest finished CI run on main in which every job not excluded succeeded
    /// (skipped jobs are left out), plus dco. With <c>--exclude macos</c>, a macOS job that never got a runner does not
    /// block it.
    /// </summary>
    private List<string> RequiredChecks(string slug, IReadOnlyCollection<string> exclude)
    {
        bool Kept(string name) => !exclude.Any(x => name.Contains(x, StringComparison.OrdinalIgnoreCase));
        // Not ?status=: GitHub's filter misses a run whose result came from a re-run (CheeseTest, 2026-12-10). The jobs
        // endpoint gives the latest attempt.
        var runs = Api($"repos/{slug}/actions/workflows/ci.yml/runs?branch=main&per_page=10")?["workflow_runs"]?.AsArray() ?? [];
        foreach (var run in runs.Where(r => r?["status"]?.GetValue<string>() == "completed").Select(r => r?["id"]?.GetValue<long>()).OfType<long>())
        {
            var jobs = (Api($"repos/{slug}/actions/runs/{run}/jobs?per_page=100")?["jobs"]?.AsArray() ?? [])
                .Select(j => (Name: j?["name"]?.GetValue<string>() ?? "", Conclusion: j?["conclusion"]?.GetValue<string>()))
                .Where(j => Kept(j.Name))
                .ToList();
            if (jobs.Any(j => j.Conclusion == "success") && jobs.All(j => j.Conclusion is "success" or "skipped"))
            {
                return jobs.Where(j => j.Conclusion == "success").Select(j => j.Name)
                    .Append(DcoCheck)
                    .Distinct(StringComparer.Ordinal)
                    .Order(StringComparer.Ordinal)
                    .ToList();
            }
        }
        throw new CommandException($"no CI run on main of {slug} in which every required job passed yet: push to main, wait for ci.yml to pass (--exclude leaves jobs out), then run this again.");
    }

    /// <summary>D17: PR with 0 approvals, the checks pinned to GitHub Actions and not strict, linear history, conversations resolved, no force-push or deletion, admins may bypass.</summary>
    public static JsonObject Protection(IEnumerable<string> checks) => new()
    {
        ["required_status_checks"] = new JsonObject
        {
            ["strict"] = false,
            ["checks"] = new JsonArray(checks.Select(c => (JsonNode)new JsonObject { ["context"] = c, ["app_id"] = ActionsAppId }).ToArray()),
        },
        ["enforce_admins"] = false,
        ["required_pull_request_reviews"] = new JsonObject
        {
            ["required_approving_review_count"] = 0,
            ["dismiss_stale_reviews"] = false,
            ["require_code_owner_reviews"] = false,
        },
        ["restrictions"] = null,
        ["required_linear_history"] = true,
        ["allow_force_pushes"] = false,
        ["allow_deletions"] = false,
        ["required_conversation_resolution"] = true,
    };

    /// <summary>What differs from <see cref="Protection"/> in GitHub's answer for GET branches/main/protection.</summary>
    public static IEnumerable<string> ProtectionProblems(JsonNode protection)
    {
        static bool? Enabled(JsonNode p, string key) => p[key]?["enabled"]?.GetValue<bool>();
        if (Enabled(protection, "required_linear_history") != true) yield return "main does not require a linear history";
        if (Enabled(protection, "required_conversation_resolution") != true) yield return "main does not require resolved conversations";
        if (Enabled(protection, "allow_force_pushes") != false) yield return "main allows force pushes";
        if (Enabled(protection, "allow_deletions") != false) yield return "main can be deleted";
        if (protection["required_pull_request_reviews"] is null) yield return "main does not require a pull request";
        var checks = protection["required_status_checks"]?["checks"]?.AsArray() ?? [];
        if (checks.Count == 0) yield return "main requires no status checks";
        if (!checks.Any(c => c?["context"]?.GetValue<string>() == DcoCheck)) yield return "main does not require the dco check";
        foreach (var check in checks.Where(c => c?["app_id"]?.GetValue<int>() != ActionsAppId))
        {
            yield return $"the check '{check?["context"]}' is not pinned to GitHub Actions (app {ActionsAppId})";
        }
    }

    private void RequireGh()
    {
        if (runner.Find("gh") is null)
        {
            throw new CommandException("the GitHub CLI (gh) is not on PATH: install it (https://cli.github.com), run gh auth login as an org admin, then run this again.");
        }
    }

    /// <summary>Secret scanning and push protection: free on public repos, both on (repo-settings.md).</summary>
    private static IEnumerable<string> SecretScanningProblems(JsonNode? repo)
    {
        foreach (var (key, name) in new[] { ("secret_scanning", "secret scanning"), ("secret_scanning_push_protection", "secret scanning push protection") })
        {
            if (repo?["security_and_analysis"]?[key]?["status"]?.GetValue<string>() != "enabled")
            {
                yield return $"{name} is off";
            }
        }
    }

    /// <summary>True when gh api answers the path with success (204-style endpoints have no body).</summary>
    private bool Exists(string path) => runner.Capture(new ProcessSpec("gh", ["api", path], root)).Exit == 0;

    private JsonNode? Api(string path)
    {
        var (exit, json) = runner.Capture(new ProcessSpec("gh", ["api", path], root));
        if (exit != 0)
        {
            return null;
        }
        return JsonNode.Parse(json);
    }

    private void Gh(params string[] args) => Run("gh", args);

    /// <summary>A change through gh api: logged, its JSON answer kept off the console.</summary>
    private void GhApi(params string[] args)
    {
        var spec = new ProcessSpec("gh", ["api", .. args], root);
        output.WriteLine("> " + spec);
        if (runner.Capture(spec).Exit != 0)
        {
            throw new CommandException($"{spec} failed.");
        }
    }

    private void Git(params string[] args) => Run("git", args);

    private void Run(string program, string[] args)
    {
        var spec = new ProcessSpec(program, args, root);
        if (runner.Run(spec) != 0)
        {
            throw new CommandException($"{spec} failed.");
        }
    }
}
