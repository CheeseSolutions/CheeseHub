using System.Text.Json.Nodes;
using CheeseSolutions.Build.Packages;

namespace CheeseSolutions.Build.Tests;

/// <summary>cheese packages check|build (ADR 0020) against a scripted gh, curl, gpg, apt-ftparchive, rpmsign and createrepo_c.</summary>
public sealed class PackagesTests : IDisposable
{
    private const string Site = "https://example.test/packages";
    private const string Key = "33AC33082CC2B5C1EFDAE1D103D104ED2534DA29";

    private const string Fleet = """
        { "apps": [
          { "name": "CheeseGit", "repo": "https://github.com/CheeseSolutions/CheeseGit", "status": "reference-migrating" },
          { "name": "CheeseFM", "repo": "https://github.com/CheeseSolutions/CheeseFM", "status": "migrating" },
          { "name": "NewApp", "repo": "https://github.com/CheeseSolutions/NewApp", "status": "migrating" },
          { "name": "RiffRind", "repo": "https://github.com/CheeseSolutions/RiffRind", "status": "on-hold" }
        ] }
        """;

    private readonly string _root = Directory.CreateTempSubdirectory("cheese-packages-").FullName;
    private readonly StringWriter _output = new();
    private readonly StringWriter _error = new();
    private readonly FakeRunner _runner;
    private readonly Dictionary<string, string> _env = new(StringComparer.Ordinal);

    /// <summary>owner/repo → the latest stable tag; a missing repo answers 404.</summary>
    private readonly Dictionary<string, string> _latest = new(StringComparer.Ordinal)
    {
        ["CheeseSolutions/CheeseGit"] = "v0.10.0",
        ["CheeseSolutions/CheeseFM"] = "v0.4.0",
    };

    /// <summary>The live site's state.json; null answers 404.</summary>
    private string? _liveState;

    public PackagesTests()
    {
        File.WriteAllText(Path.Combine(_root, "fleet.json"), Fleet);
        _runner = new FakeRunner(_root);
        foreach (var tool in new[] { "gh", "apt-ftparchive", "createrepo_c", "rpmsign", "gpg" })
        {
            _runner.OnPath.Add(tool);
        }
        _runner.OnCapture = spec => (spec.File, spec.Args[0]) switch
        {
            ("gh", "api") when spec.Args[1].EndsWith("/releases/latest", StringComparison.Ordinal) =>
                _latest.TryGetValue(spec.Args[1]["repos/".Length..^"/releases/latest".Length], out var tag) ? (0, $$"""{ "tag_name": "{{tag}}" }""") : (1, ""),
            ("curl", _) => _liveState is null ? (22, "") : (0, _liveState),
            ("apt-ftparchive", "--arch") => (0, $"Packages for {spec.Args[1]}\n"),
            ("apt-ftparchive", _) => (0, "Origin: CheeseSolutions\n"),
            ("gpg", "--batch") when spec.Args.Contains("--fingerprint") => (0, $"pub:u:4096:1:03D104ED2534DA29:::::::scSC:\nfpr:::::::::{Key}:\n"),
            _ => null,
        };
        _runner.OnRun = spec =>
        {
            switch (spec.File, spec.Args[0])
            {
                case ("gh", "release"):
                    var dir = FakeRunner.Value(spec.Args, "--dir");
                    var version = spec.Args[2].TrimStart('v');
                    var name = FakeRunner.Value(spec.Args, "--repo").Split('/')[1].ToLowerInvariant();
                    Directory.CreateDirectory(dir);
                    foreach (var file in new[] { $"{name}_{version}_amd64.deb", $"{name}_{version}_arm64.deb", $"{name}-{version}-1.x86_64.rpm", $"{name}-{version}-1.aarch64.rpm" })
                    {
                        File.WriteAllText(Path.Combine(dir, file), file);
                    }
                    return 0;
                case ("gpg", _):
                    File.WriteAllText(Path.Combine(spec.WorkingDirectory, FakeRunner.Value(spec.Args, "--output")), "signed");
                    return 0;
                case ("createrepo_c", _):
                    Directory.CreateDirectory(Path.Combine(spec.WorkingDirectory, "repodata"));
                    File.WriteAllText(Path.Combine(spec.WorkingDirectory, "repodata", "repomd.xml"), "<repomd/>");
                    return 0;
                default:
                    return null;
            }
        };
    }

    public void Dispose()
    {
        _output.Dispose();
        _error.Dispose();
        Directory.Delete(_root, recursive: true);
    }

    private int Cheese(params string[] args) =>
        Cli.Run(["packages", .. args], new(_root, _output, _error, _runner, TimeProvider.System, Environment: n => _env.GetValueOrDefault(n)));

    private static string LiveState(string git, string fm) => $$"""{ "apps": { "CheeseFM": "{{fm}}", "CheeseGit": "{{git}}" } }""";

    [Fact]
    public void FleetAppsSkipsAppsOnHold()
    {
        var apps = PackagesCommand.FleetApps(Fleet).ToList();

        Assert.Equal([("CheeseGit", "CheeseSolutions/CheeseGit", (string?)null), ("CheeseFM", "CheeseSolutions/CheeseFM", null), ("NewApp", "CheeseSolutions/NewApp", null)], apps);
    }

    [Theory]
    [InlineData("cheesegit_0.10.0_amd64.deb", "cheesegit", "amd64")]
    [InlineData("/x/cheesefm_0.4.0_arm64.deb", "cheesefm", "arm64")]
    public void DebInfoReadsNameAndArch(string file, string name, string arch) =>
        Assert.Equal((name, arch), PackagesCommand.DebInfo(file));

    [Theory]
    [InlineData("cheesegit-0.10.0-1.x86_64.rpm", "x86_64")]
    [InlineData("cheesefm-0.4.0-1.aarch64.rpm", "aarch64")]
    public void RpmArchReadsArch(string file, string arch) => Assert.Equal(arch, PackagesCommand.RpmArch(file));

    [Fact]
    public void UnknownArchitecturesAreErrors()
    {
        Assert.Throws<CommandException>(() => PackagesCommand.DebInfo("app_1.0_i386.deb"));
        Assert.Throws<CommandException>(() => PackagesCommand.RpmArch("app-1.0-1.noarch.rpm"));
    }

    [Fact]
    public void CheckWithoutLiveStateIsChanged()
    {
        Assert.Equal(0, Cheese("check", "--fleet", "fleet.json", "--site", Site));

        var text = _output.ToString();
        Assert.Contains("changed=true", text, StringComparison.Ordinal);
        Assert.Contains("tags=CheeseGit@v0.10.0 CheeseFM@v0.4.0", text, StringComparison.Ordinal);
        Assert.Contains("NewApp: no stable release, skipped", _error.ToString(), StringComparison.Ordinal);
        // The workflow copies stdout to $GITHUB_OUTPUT, which accepts only key=value lines.
        Assert.All(text.Split('\n', StringSplitOptions.RemoveEmptyEntries), line => Assert.Matches("^[a-z]+=", line));
        Assert.Contains($"curl -fsSL {Site}/state.json", _runner.Commands);
    }

    [Fact]
    public void CheckWithTheSameTagsIsUnchanged()
    {
        _liveState = LiveState("v0.10.0", "v0.4.0");

        Assert.Equal(0, Cheese("check", "--fleet", "fleet.json", "--site", Site));

        Assert.Contains("changed=false", _output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void CheckWithANewReleaseIsChanged()
    {
        _liveState = LiveState("v0.9.0", "v0.4.0");

        Assert.Equal(0, Cheese("check", "--fleet", "fleet.json", "--site", Site));

        Assert.Contains("changed=true", _output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void CheckReadsTheHubFleetThroughGhByDefault()
    {
        _runner.OnCapture = spec => spec.Args is ["api", "repos/CheeseSolutions/CheeseHub/contents/fleet.json", ..] ? (0, """{ "apps": [] }""") : null;

        Assert.Equal(0, Cheese("check", "--site", Site));

        Assert.Contains("tags=", _output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void BuildWritesTheSignedSite()
    {
        _env[PackagesCommand.PassphraseVariable] = "secret";

        Assert.Equal(0, Cheese("build", "--fleet", "fleet.json", "--site", Site + "/", "--key", Key, "-o", "site"));

        var site = Path.Combine(_root, "site");
        Assert.True(File.Exists(Path.Combine(site, "apt/pool/main/c/cheesegit/cheesegit_0.10.0_amd64.deb")));
        Assert.True(File.Exists(Path.Combine(site, "apt/pool/main/c/cheesefm/cheesefm_0.4.0_arm64.deb")));
        Assert.Equal("Packages for arm64\n", File.ReadAllText(Path.Combine(site, "apt/dists/stable/main/binary-arm64/Packages")));
        Assert.True(File.Exists(Path.Combine(site, "apt/dists/stable/main/binary-amd64/Packages.gz")));
        foreach (var signed in new[] { "apt/dists/stable/InRelease", "apt/dists/stable/Release.gpg", "rpm/x86_64/repodata/repomd.xml.asc", "rpm/aarch64/repodata/repomd.xml.asc", "cheesesolutions.asc" })
        {
            Assert.True(File.Exists(Path.Combine(site, signed)), signed);
        }
        Assert.True(File.Exists(Path.Combine(site, "rpm/aarch64/cheesegit-0.10.0-1.aarch64.rpm")));
        Assert.Contains($"baseurl={Site}/rpm/$basearch", File.ReadAllText(Path.Combine(site, "cheesesolutions.repo")), StringComparison.Ordinal);
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(LiveState("v0.10.0", "v0.4.0")), JsonNode.Parse(File.ReadAllText(Path.Combine(site, "state.json")))));
        var index = File.ReadAllText(Path.Combine(site, "index.html"));
        Assert.Contains(Key, index, StringComparison.Ordinal);
        Assert.Contains("sudo apt install cheesegit", index, StringComparison.Ordinal);

        var rpmsign = _runner.Calls.Where(c => c.File == "rpmsign").ToList();
        Assert.Equal(2, rpmsign.Count);
        Assert.Contains($"_gpg_name {Key}", rpmsign[0].Args);
        Assert.Contains("__gpg /usr/bin/gpg", rpmsign[0].Args);
        Assert.Contains(rpmsign[0].Args, a => a.StartsWith("_gpg_sign_cmd_extra_args --batch --pinentry-mode loopback --passphrase-file ", StringComparison.Ordinal));
        Assert.All(_runner.Calls.Where(c => c.File == "gpg" && c.Args.Contains("--output")), c => Assert.Contains("--passphrase-file", c.Args));
        // The passphrase file and the downloads are gone afterwards.
        var passFile = FakeRunner.Value(_runner.Calls.First(c => c.File == "gpg" && c.Args.Contains("--passphrase-file")).Args, "--passphrase-file");
        Assert.False(File.Exists(passFile));
    }

    [Fact]
    public void BuildWithoutPassphraseUsesNoLoopback()
    {
        Assert.Equal(0, Cheese("build", "--fleet", "fleet.json", "--key", Key, "-o", "site"));

        Assert.DoesNotContain(_runner.Calls, c => c.Args.Any(a => a.Contains("loopback", StringComparison.Ordinal)));
    }

    [Fact]
    public void BuildNeedsTheTools()
    {
        _runner.OnPath.Remove("createrepo_c");

        Assert.Equal(1, Cheese("build", "--fleet", "fleet.json", "--key", Key, "-o", "site"));

        Assert.Contains("createrepo_c is not on PATH", _error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void BuildRefusesAFolderThatIsNotEmpty()
    {
        Directory.CreateDirectory(Path.Combine(_root, "site"));
        File.WriteAllText(Path.Combine(_root, "site", "old"), "");

        Assert.Equal(1, Cheese("build", "--fleet", "fleet.json", "--key", Key, "-o", "site"));

        Assert.Contains("is not empty", _error.ToString(), StringComparison.Ordinal);
    }
}
