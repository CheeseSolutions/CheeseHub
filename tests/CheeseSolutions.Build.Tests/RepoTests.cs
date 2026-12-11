using System.Text.Json.Nodes;
using CheeseSolutions.Build.GitHub;

namespace CheeseSolutions.Build.Tests;

/// <summary>cheese repo create|protect|check against a scripted gh (docs/guides/repo-settings.md, ADR 0019).</summary>
public sealed class RepoTests : IDisposable
{
    private const string Slug = "CheeseSolutions/CheeseTest";

    private readonly AppRepo _repo = new();
    private readonly StringWriter _output = new();
    private readonly StringWriter _error = new();
    private readonly FakeRunner _runner;

    /// <summary>gh api path → JSON; a missing path answers 404 (exit 1).</summary>
    private readonly Dictionary<string, string> _api = new(StringComparer.Ordinal);

    /// <summary>The protection JSON that cheese repo protect sent.</summary>
    private JsonNode? _sentProtection;

    public RepoTests()
    {
        _runner = new FakeRunner(_repo.Root);
        _runner.OnPath.Add("gh");
        _runner.OnCapture = spec =>
        {
            if (spec.File != "gh" || spec.Args[0] != "api") return null;
            if (spec.Args.Contains("-X"))
            {
                if (spec.Args.Contains("--input")) _sentProtection = JsonNode.Parse(File.ReadAllText(FakeRunner.Value(spec.Args, "--input")));
                return (0, "{}");
            }
            return _api.TryGetValue(spec.Args[1], out var json) ? (0, json) : (1, "");
        };
    }

    public void Dispose()
    {
        _output.Dispose();
        _error.Dispose();
        _repo.Dispose();
    }

    private int Cheese(params string[] args) => Cli.Run(["repo", .. args], new(_repo.Root, _output, _error, _runner, TimeProvider.System));

    private static string Repo(bool isPrivate = false, bool squashOnly = true, bool scanning = true) =>
        $$"""{ "private": {{(isPrivate ? "true" : "false")}}, "allow_squash_merge": true, "allow_merge_commit": {{(squashOnly ? "false" : "true")}}, "allow_rebase_merge": false, "delete_branch_on_merge": true, "security_and_analysis": { "secret_scanning": { "status": "{{(scanning ? "enabled" : "disabled")}}" }, "secret_scanning_push_protection": { "status": "{{(scanning ? "enabled" : "disabled")}}" } } }""";

    private const string AlertsPath = $"repos/{Slug}/vulnerability-alerts";

    private const string RunsPath = $"repos/{Slug}/actions/workflows/ci.yml/runs?branch=main&per_page=10";

    /// <summary>CI runs on main, newest first: run id → its jobs (none: still in progress).</summary>
    private void Runs(params (long Id, (string Name, string Conclusion)[] Jobs)[] runs)
    {
        _api[RunsPath] = new JsonObject { ["workflow_runs"] = new JsonArray(runs.Select(r => (JsonNode)new JsonObject { ["id"] = r.Id, ["status"] = r.Jobs.Length == 0 ? "in_progress" : "completed" }).ToArray()) }.ToJsonString();
        foreach (var (id, jobs) in runs)
        {
            _api[$"repos/{Slug}/actions/runs/{id}/jobs?per_page=100"] = new JsonObject
            {
                ["jobs"] = new JsonArray(jobs.Select(j => (JsonNode)new JsonObject { ["name"] = j.Name, ["conclusion"] = j.Conclusion }).ToArray()),
            }.ToJsonString();
        }
    }

    private void GreenRun(params (string Name, string Conclusion)[] jobs) => Runs((42, jobs));

    [Fact]
    public void Create_local_makes_the_repo_and_a_signed_off_first_commit_without_GitHub()
    {
        Assert.Equal(0, Cheese("create", "--local"));
        Assert.Equal(
            ["git init -q -b main", "git add -A", "git commit -q -s -m \"Initial commit from dotnet new cheese-app\""],
            _runner.Commands);
    }

    [Fact]
    public void Create_makes_a_private_repo_with_squash_merge_only()
    {
        Directory.CreateDirectory(Path.Combine(_repo.Root, ".git"));
        Assert.Equal(0, Cheese("create"));
        Assert.Equal(
            [
                $"gh repo create {Slug} --private --source . --remote origin --push",
                $"gh api -X PATCH repos/{Slug} -F allow_squash_merge=true -F allow_merge_commit=false -F allow_rebase_merge=false -F delete_branch_on_merge=true",
            ],
            _runner.Commands);
        Assert.Contains("when it goes public", _output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Create_public_and_the_repo_from_cheese_json()
    {
        Directory.CreateDirectory(Path.Combine(_repo.Root, ".git"));
        _repo.Write("cheese.json", """{ "app": { "repo": "Someone/Else" } }""");
        Assert.Equal(0, Cheese("create", "--public"));
        Assert.Equal("gh repo create Someone/Else --public --source . --remote origin --push", _runner.Commands.First());
    }

    [Fact]
    public void Without_gh_it_says_how_to_get_it()
    {
        _runner.OnPath.Clear();
        Directory.CreateDirectory(Path.Combine(_repo.Root, ".git"));
        Assert.Equal(1, Cheese("create"));
        Assert.Contains("gh) is not on PATH", _error.ToString(), StringComparison.Ordinal);
        Assert.Empty(_runner.Calls);
    }

    [Fact]
    public void Protect_refuses_a_private_repo()
    {
        _api[$"repos/{Slug}"] = Repo(isPrivate: true);
        Assert.Equal(1, Cheese("protect"));
        Assert.Contains("is private", _error.ToString(), StringComparison.Ordinal);
        Assert.Null(_sentProtection);
    }

    [Fact]
    public void Protect_needs_a_green_run_on_main()
    {
        _api[$"repos/{Slug}"] = Repo();
        Runs((7, [("ci / checks", "failure"), ("ci / test (ubuntu-22.04)", "success")]));
        Assert.Equal(1, Cheese("protect"));
        Assert.Contains("in which every required job passed", _error.ToString(), StringComparison.Ordinal);
        Assert.Null(_sentProtection);
    }

    [Fact]
    public void Protect_requires_the_green_jobs_and_dco_pinned_to_GitHub_Actions()
    {
        _api[$"repos/{Slug}"] = Repo();
        GreenRun(("ci / checks", "success"), ("ci / test (ubuntu-22.04)", "success"), ("ci / test (macos-latest)", "success"),
            ("ci / size (ubuntu-22.04, linux-x64)", "success"), ("ci / fragment", "skipped"));

        Assert.Equal(0, Cheese("protect", "--exclude", "macos"));

        Assert.Contains($"gh api -X PUT repos/{Slug}/private-vulnerability-reporting", _runner.Commands);
        Assert.Contains($"gh api -X PUT {AlertsPath}", _runner.Commands);
        var checks = _sentProtection!["required_status_checks"]!["checks"]!.AsArray();
        Assert.Equal(
            ["ci / checks", "ci / size (ubuntu-22.04, linux-x64)", "ci / test (ubuntu-22.04)", "dco"],
            checks.Select(c => c!["context"]!.GetValue<string>()));
        Assert.All(checks, c => Assert.Equal(RepoCommand.ActionsAppId, c!["app_id"]!.GetValue<int>()));
        Assert.False(_sentProtection["required_status_checks"]!["strict"]!.GetValue<bool>());
        Assert.True(_sentProtection["required_linear_history"]!.GetValue<bool>());
        Assert.True(_sentProtection["required_conversation_resolution"]!.GetValue<bool>());
        Assert.Equal(0, _sentProtection["required_pull_request_reviews"]!["required_approving_review_count"]!.GetValue<int>());
        Assert.False(_sentProtection["enforce_admins"]!.GetValue<bool>());
        Assert.False(_sentProtection["allow_force_pushes"]!.GetValue<bool>());
    }

    [Fact]
    public void Protect_again_leaves_vulnerability_reporting_that_is_on()
    {
        _api[$"repos/{Slug}"] = Repo();
        _api[$"repos/{Slug}/private-vulnerability-reporting"] = """{ "enabled": true }""";
        GreenRun(("ci / checks", "success"));

        Assert.Equal(0, Cheese("protect"));

        Assert.DoesNotContain($"gh api -X PUT repos/{Slug}/private-vulnerability-reporting", _runner.Commands);
        Assert.NotNull(_sentProtection);
    }

    [Fact]
    public void Protect_turns_on_secret_scanning_and_Dependabot_alerts_only_when_off()
    {
        _api[$"repos/{Slug}"] = Repo(scanning: false);
        GreenRun(("ci / checks", "success"));
        Assert.Equal(0, Cheese("protect"));
        Assert.Contains(_runner.Commands, c => c.StartsWith($"gh api -X PATCH repos/{Slug} -f security_and_analysis[secret_scanning][status]=enabled", StringComparison.Ordinal));

        _runner.Calls.Clear();
        _api[$"repos/{Slug}"] = Repo();
        _api[AlertsPath] = "";
        Assert.Equal(0, Cheese("protect"));
        Assert.DoesNotContain(_runner.Commands, c => c.Contains("-X PATCH", StringComparison.Ordinal) || c.Contains($"-X PUT {AlertsPath}", StringComparison.Ordinal));
    }

    [Fact]
    public void Protect_takes_the_newest_run_whose_kept_jobs_passed()
    {
        _api[$"repos/{Slug}"] = Repo();
        Runs(
            (10, []),
            (9, [("ci / checks", "failure"), ("ci / test (ubuntu-22.04)", "success")]),
            (8, [("ci / checks", "success"), ("ci / test (ubuntu-22.04)", "success"), ("ci / test (macos-latest)", "cancelled")]));

        Assert.Equal(1, Cheese("protect"));
        Assert.Null(_sentProtection);

        Assert.Equal(0, Cheese("protect", "--exclude", "macos"));
        Assert.Equal(
            ["ci / checks", "ci / test (ubuntu-22.04)", "dco"],
            _sentProtection!["required_status_checks"]!["checks"]!.AsArray().Select(c => c!["context"]!.GetValue<string>()));
    }

    private void Protected(string contexts, int appId = RepoCommand.ActionsAppId) =>
        _api[$"repos/{Slug}/branches/main/protection"] = $$"""
            { "required_status_checks": { "checks": [ {{string.Join(", ", contexts.Split(',').Select(c => $$"""{ "context": "{{c}}", "app_id": {{appId}} }"""))}} ] },
              "required_pull_request_reviews": { "required_approving_review_count": 0 },
              "required_linear_history": { "enabled": true }, "required_conversation_resolution": { "enabled": true },
              "allow_force_pushes": { "enabled": false }, "allow_deletions": { "enabled": false } }
            """;

    [Fact]
    public void Check_passes_on_a_repo_set_up_as_the_guide_says()
    {
        _api[$"repos/{Slug}"] = Repo();
        _api[$"repos/{Slug}/private-vulnerability-reporting"] = """{ "enabled": true }""";
        _api[AlertsPath] = "";
        Protected("ci / checks,dco");
        Assert.Equal(0, Cheese("check"));
        Assert.Contains("settings match", _output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Check_reports_every_difference()
    {
        _api[$"repos/{Slug}"] = Repo(squashOnly: false, scanning: false);
        _api[$"repos/{Slug}/private-vulnerability-reporting"] = """{ "enabled": false }""";
        Protected("ci / checks", appId: 1);
        Assert.Equal(1, Cheese("check"));
        var output = _output.ToString();
        Assert.Contains("allow_merge_commit should be false", output, StringComparison.Ordinal);
        Assert.Contains("private vulnerability reporting is off", output, StringComparison.Ordinal);
        Assert.Contains("secret scanning is off", output, StringComparison.Ordinal);
        Assert.Contains("secret scanning push protection is off", output, StringComparison.Ordinal);
        Assert.Contains("Dependabot alerts are off", output, StringComparison.Ordinal);
        Assert.Contains("does not require the dco check", output, StringComparison.Ordinal);
        Assert.Contains("'ci / checks' is not pinned to GitHub Actions", output, StringComparison.Ordinal);
    }

    [Fact]
    public void Check_on_a_private_repo_skips_what_GitHub_Free_lacks()
    {
        _api[$"repos/{Slug}"] = Repo(isPrivate: true);
        Assert.Equal(0, Cheese("check"));
        Assert.Contains("is private", _output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Check_without_protection_says_so()
    {
        _api[$"repos/{Slug}"] = Repo();
        _api[$"repos/{Slug}/private-vulnerability-reporting"] = """{ "enabled": true }""";
        Assert.Equal(1, Cheese("check"));
        Assert.Contains("main has no branch protection", _output.ToString(), StringComparison.Ordinal);
    }
}
