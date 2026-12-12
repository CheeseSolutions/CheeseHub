using CheeseSolutions.Build.Doctor;

namespace CheeseSolutions.Build.Tests;

public sealed class CheeseJsonTests : IDisposable
{
    private readonly AppRepo _repo = new();

    public void Dispose() => _repo.Dispose();

    private (CheeseJson? Manifest, string? Problem) Load(string json)
    {
        _repo.Write("cheese.json", json);
        return CheeseJson.Load(new Repo(_repo.Root));
    }

    [Fact]
    public void Packaging_fields_are_read_with_the_standard_rids_as_default()
    {
        var (m, problem) = Load("""
            { "app": { "project": "src/CheeseTest", "id": "io.github.CheeseSolutions.CheeseTest" },
              "sizeBudgetMB": { "linux-x64": 60, "win-x64": 42.5 },
              "distroProperties": { "CheeseTestUpdater": false, "Flavor": "distro" } }
            """);

        Assert.Null(problem);
        Assert.Equal("src/CheeseTest", m!.AppProject);
        Assert.Equal(CheeseJson.DefaultRids, m.Rids);
        Assert.Equal(42.5, m.SizeBudgetMB["win-x64"]);
        Assert.Equal(new Dictionary<string, string> { ["CheeseUpdater"] = "false", ["CheeseTestUpdater"] = "false", ["Flavor"] = "distro" }, m.DistroProperties);
    }

    [Fact]
    public void The_distro_build_turns_the_updater_off_unless_cheese_json_says_otherwise()
    {
        Assert.Equal(CheeseJson.DefaultDistroProperties, Load("{}").Manifest!.DistroProperties);
        Assert.Equal("true", Load("""{ "distroProperties": { "CheeseUpdater": true } }""").Manifest!.DistroProperties["CheeseUpdater"]);
    }

    [Theory]
    [InlineData("""{ "rids": [] }""", "non-empty list")]
    [InlineData("""{ "rids": ["linux-x64"], "sizeBudgetMB": { "win-x64": 40 } }""", "not in \"rids\"")]
    [InlineData("""{ "sizeBudgetMB": { "linux-x64": "60" } }""", "positive number")]
    [InlineData("""{ "sizeBudgetMB": { "linux-x64": 0 } }""", "positive number")]
    [InlineData("""{ "app": "src/App" }""", "\"app\" must be an object")]
    [InlineData("""{ "app": { "project": "" } }""", "app.project")]
    [InlineData("""{ "app": { "linuxName": "CheeseGit" } }""", "lower-case package name")]
    [InlineData("""{ "distroProperties": { "X": [1] } }""", "not a single value")]
    [InlineData("""{ "exceptions": { "tests": " " } }""", "needs a written reason")]
    public void Unusable_fields_are_reported(string json, string message)
    {
        var (m, problem) = Load(json);

        Assert.Null(m);
        Assert.Contains(message, problem, StringComparison.Ordinal);
    }

    [Fact]
    public void Doctor_reports_an_unusable_manifest()
    {
        _repo.Write("cheese.json", """{ "rids": [] }""");

        Assert.Contains("cheese-json", _repo.WarningIds());
    }
}

public sealed class PublishCommandTests : IDisposable
{
    private readonly AppRepo _repo = new();
    private readonly FakeRunner _runner;
    private readonly StringWriter _output = new();
    private readonly StringWriter _error = new();

    public PublishCommandTests()
    {
        _runner = new(_repo.Root);
        _repo.Write("cheese.json", """
            { "app": { "project": "src/CheeseTest" },
              "rids": ["linux-x64", "win-x64"],
              "sizeBudgetMB": { "linux-x64": 1 },
              "distroProperties": { "CheeseTestUpdater": "false" } }
            """);
    }

    public void Dispose()
    {
        _output.Dispose();
        _error.Dispose();
        _repo.Dispose();
    }

    private int Publish(long bytes, params string[] args)
    {
        _runner.PublishBytes = bytes;
        return Cli.Run(["publish", .. args], new(_repo.Root, _output, _error, _runner, TimeProvider.System));
    }

    [Fact]
    public void Publishes_the_app_project_and_checks_the_budget()
    {
        Assert.Equal(0, Publish(900_000, "-r", "linux-x64", "--version", "v1.2.3"));

        var folder = Path.Combine(_repo.Root, "artifacts", "publish", "linux-x64");
        Assert.Equal(["publish", "src/CheeseTest", "-c", "Release", "-r", "linux-x64", "-o", folder, "--nologo", "-p:Version=1.2.3"], _runner.Calls.Single().Args);
        Assert.Contains("linux-x64: 0.9 MB of 1 MB", _output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Over_budget_fails()
    {
        Assert.Equal(1, Publish(1_100_000, "-r", "linux-x64"));

        Assert.Contains("linux-x64: 1.1 MB of 1 MB (over by 0.1 MB)", _output.ToString(), StringComparison.Ordinal);
        Assert.Contains("over its size budget", _error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void A_rid_without_a_budget_is_measured_only()
    {
        Assert.Equal(0, Publish(5_000_000, "--runtime", "win-x64"));

        Assert.Contains("win-x64: 5.0 MB (no budget yet", _output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Distro_adds_the_distro_properties_and_its_own_folder()
    {
        Assert.Equal(0, Publish(10, "-r", "linux-x64", "--distro"));

        var args = _runner.Calls.Single().Args;
        Assert.Equal("-p:CheeseTestUpdater=false", args[^1]);
        Assert.EndsWith(Path.Combine("publish", "linux-x64-distro"), FakeRunner.Value(args, "-o"), StringComparison.Ordinal);
    }

    [Fact]
    public void The_default_folder_starts_empty_and_a_given_one_must_be()
    {
        _repo.Write("artifacts/publish/linux-x64/stale.bin", new string('x', 2_000_000));
        Assert.Equal(0, Publish(10, "-r", "linux-x64"));

        _repo.Write("out/leftover", "x");
        Assert.Equal(1, Publish(10, "-r", "linux-x64", "-o", "out"));
        Assert.Contains("not empty", _error.ToString(), StringComparison.Ordinal);
        Assert.Single(_runner.Calls);
    }

    [Theory]
    [InlineData(1, "-r", "osx-arm64")]
    [InlineData(1, "-r", "linux-x64", "--version", "1.2")]
    [InlineData(2, "--version", "1.2.3")]
    [InlineData(2, "-r", "linux-x64", "--bogus")]
    public void Bad_arguments_publish_nothing(int exit, params string[] args)
    {
        Assert.Equal(exit, Publish(10, args));
        Assert.Empty(_runner.Calls);
    }

    [Fact]
    public void A_manifest_without_an_app_project_cannot_publish()
    {
        _repo.Write("cheese.json", "{}");

        Assert.Equal(1, Publish(10, "-r", "linux-x64"));
        Assert.Contains("no \"app\"", _error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void A_failed_publish_fails_before_measuring()
    {
        _runner.Fail = ("dotnet", "publish", 3);

        Assert.Equal(1, Publish(10, "-r", "linux-x64"));
        Assert.Contains("exit code 3", _error.ToString(), StringComparison.Ordinal);
    }
}
