namespace CheeseSolutions.Build.Tests;

public sealed class FleetTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("cheese-fleet-").FullName;
    private readonly FakeRunner _runner;

    public FleetTests()
    {
        _runner = new FakeRunner(_root);
        Directory.CreateDirectory(Hub);
        File.WriteAllText(Path.Combine(Hub, "fleet.json"), """
            { "apps": [
              { "name": "AppA", "repo": "https://github.com/CheeseSolutions/AppA", "localPath": "../AppA", "status": "migrating" },
              { "name": "AppB", "repo": "https://github.com/CheeseSolutions/AppB", "localPath": "../AppB", "status": "migrating" },
              { "name": "Held", "repo": "https://github.com/CheeseSolutions/Held", "localPath": "../Held", "status": "on-hold" }
            ] }
            """);
        Clone("AppA", "0.13.0");
        Clone("AppB", "0.13.0");
        _runner.OnCapture = spec => spec.Args is ["pr", "list", ..]
            ? (0, spec.Args[3] == "CheeseSolutions/AppA" ? """[{ "number": 7, "title": "Update CheeseHub" }]""" : "[]")
            : spec.Args is ["pr", "create", ..] ? (0, $"https://github.com/{spec.Args[3]}/pull/1\n") : null;
    }

    private string Hub => Path.Combine(_root, "hub");

    private string Output { get; set; } = "";

    public void Dispose()
    {
        foreach (var file in Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }
        Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void Status_shows_branch_changes_tracking_pins_and_prs_and_leaves_out_on_hold_apps()
    {
        Write("AppB", "global.json", Global("0.14.0"));
        Write("AppB", "notes.txt", "x");

        Assert.Equal(0, Cheese("fleet", "status"));

        Assert.Contains("AppA: main | clean | ahead 0, behind 0 | hub 0.13.0 | 1 open PR(s): #7 Update CheeseHub", Output, StringComparison.Ordinal);
        Assert.Contains("AppB: main | 2 changed | ahead 0, behind 0 | hub MIXED 0.14.0/0.13.0 | no open PRs", Output, StringComparison.Ordinal);
        Assert.DoesNotContain("Held", Output, StringComparison.Ordinal);
    }

    [Fact]
    public void App_filter_reaches_an_on_hold_app_and_rejects_unknown_names()
    {
        Assert.Equal(0, Cheese("fleet", "status", "--app", "held", "--no-prs"));
        Assert.Contains("Held: not cloned", Output, StringComparison.Ordinal);
        Assert.DoesNotContain("AppA", Output, StringComparison.Ordinal);

        Assert.Equal(1, Cheese("fleet", "status", "--app", "Nope"));
    }

    [Fact]
    public void Clone_clones_only_missing_apps_with_gh()
    {
        Assert.Equal(0, Cheese("fleet", "clone", "--app", "AppA", "--app", "Held"));

        var call = Assert.Single(_runner.Calls);
        Assert.Equal(["repo", "clone", "CheeseSolutions/Held", Path.Combine(_root, "Held")], call.Args);
        Assert.Contains("AppA: present", Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_runs_in_each_app_folder_and_fails_when_one_fails()
    {
        _runner.OnRun = spec => spec.WorkingDirectory.EndsWith("AppB", StringComparison.Ordinal) ? 3 : 0;

        Assert.Equal(1, Cheese("fleet", "run", "--", "dotnet", "cheese", "doctor", "--strict"));

        Assert.Equal([Path.Combine(_root, "AppA"), Path.Combine(_root, "AppB")], _runner.Calls.Select(c => c.WorkingDirectory));
        Assert.All(_runner.Calls, c => Assert.Equal(["cheese", "doctor", "--strict"], c.Args));
        Assert.Contains("Failed in: AppB.", Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Pr_commits_signed_off_pushes_and_opens_a_pr_only_where_something_changed()
    {
        Write("AppA", "global.json", Global("9.9.9"));
        File.WriteAllText(Path.Combine(_root, "body.md"), "Why it changes.\n");

        Assert.Equal(0, Cheese("fleet", "pr", "--branch", "ci-fix", "--title", "Fix CI", "--body-file", "../body.md", "--trailer", "Co-Authored-By: Bot <bot@example.invalid>"));

        var a = new Git(Path.Combine(_root, "AppA"));
        Assert.Equal("main", a.Run("rev-parse", "--abbrev-ref", "HEAD").Trim());
        Assert.Empty(a.Lines("status", "--porcelain"));
        var message = new Git(Origin("AppA")).Run("log", "-1", "--format=%B", "ci-fix");
        Assert.StartsWith("Fix CI\n\nWhy it changes.\n", message, StringComparison.Ordinal);
        Assert.Contains("Signed-off-by: Test <test@example.invalid>", message, StringComparison.Ordinal);
        Assert.Contains("Co-Authored-By: Bot <bot@example.invalid>", message, StringComparison.Ordinal);

        var create = Assert.Single(_runner.Calls, c => c.Args is ["pr", "create", ..]);
        Assert.Equal(["pr", "create", "-R", "CheeseSolutions/AppA", "--base", "main", "--head", "ci-fix", "--title", "Fix CI", "--body", "Why it changes.\n"], create.Args);
        Assert.Contains("AppA: https://github.com/CheeseSolutions/AppA/pull/1", Output, StringComparison.Ordinal);
        Assert.Contains("AppB: no changes; skipped", Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Pr_commits_untracked_files_only_when_named_and_skips_an_app_with_a_stray_one()
    {
        Write("AppA", "global.json", Global("9.9.9"));
        Write("AppA", "changes/unreleased/fix.md", "fragment\n");
        Write("AppB", "global.json", Global("9.9.9"));
        Write("AppB", "id_ed25519", "secret\n");

        Assert.Equal(1, Cheese("fleet", "pr", "--branch", "ci-fix", "--title", "Fix CI", "--include", "changes/unreleased"));

        var files = new Git(Origin("AppA")).Run("show", "--name-only", "--format=", "ci-fix");
        Assert.Contains("changes/unreleased/fix.md", files, StringComparison.Ordinal);
        Assert.Contains("AppB: untracked id_ed25519; skipped", Output, StringComparison.Ordinal);
        Assert.Single(_runner.Calls, c => c.Args is ["pr", "create", "-R", "CheeseSolutions/AppA", ..]);
        var b = new Git(Path.Combine(_root, "AppB"));
        Assert.Equal("main", b.Run("rev-parse", "--abbrev-ref", "HEAD").Trim());
        Assert.Empty(b.Lines("branch", "--list", "ci-fix"));
    }

    [Fact]
    public void Pr_skips_an_app_that_is_not_on_the_base_branch()
    {
        var a = new Git(Path.Combine(_root, "AppA"));
        a.Run("switch", "-q", "-c", "mine");
        Write("AppA", "x.txt", "x");

        Assert.Equal(1, Cheese("fleet", "pr", "--app", "AppA", "--branch", "b", "--title", "t"));

        Assert.Contains("AppA: on branch mine, not main; skipped", Output, StringComparison.Ordinal);
        Assert.DoesNotContain(_runner.Calls, c => c.Args is ["pr", "create", ..]);
    }

    private static string Global(string version) =>
        $$"""{ "sdk": { "version": "11.0.100" }, "msbuild-sdks": { "CheeseSolutions.Sdk": "{{version}}" } }""";

    private string Origin(string app) => Path.Combine(_root, "origins", app + ".git");

    /// <summary>A bare origin and a clone of it at ../app with hub pins at <paramref name="version"/>, on main.</summary>
    private void Clone(string app, string version)
    {
        Directory.CreateDirectory(Origin(app));
        new Git(Origin(app)).Run("init", "-q", "--bare", "-b", "main");
        var path = Path.Combine(_root, app);
        Directory.CreateDirectory(path);
        var git = new Git(path);
        git.Run("init", "-q", "-b", "main");
        git.Run("config", "user.name", "Test");
        git.Run("config", "user.email", "test@example.invalid");
        git.Run("config", "maintenance.auto", "false");
        git.Run("config", "gc.auto", "0");
        Write(app, "global.json", Global(version));
        Write(app, ".config/dotnet-tools.json", $$"""{ "tools": { "cheesesolutions.build": { "version": "{{version}}" } } }""");
        git.Run("add", "-A");
        git.Run("commit", "-q", "-m", "initial");
        git.Run("remote", "add", "origin", Origin(app));
        git.Run("push", "-q", "-u", "origin", "main");
    }

    private void Write(string app, string file, string text)
    {
        var full = Path.Combine(_root, app, file);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, text);
    }

    private int Cheese(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exit = Cli.Run(args, new(Hub, output, error, _runner, TimeProvider.System));
        Output = (output + error.ToString()).Replace("\r\n", "\n", StringComparison.Ordinal);
        return exit;
    }
}
