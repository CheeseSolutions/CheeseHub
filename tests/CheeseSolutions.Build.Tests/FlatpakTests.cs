using CheeseSolutions.Build.Packages;

namespace CheeseSolutions.Build.Tests;

/// <summary>cheese flatpak check|build|publish (ADR 0021) against a scripted gh, curl, flatpak-builder, ostree, flatpak and gpg.</summary>
public sealed class FlatpakTests : IDisposable
{
    private const string Site = "https://example.test/flatpak";
    private const string Key = "CC658973533D3CE215272E79A91FC8097C2D265C";
    private const string GitId = "io.github.CheeseSolutions.CheeseGit";
    private const string FmId = "io.github.CheeseSolutions.CheeseFM";

    private const string Fleet = """
        { "apps": [
          { "name": "CheeseGit", "repo": "https://github.com/CheeseSolutions/CheeseGit", "appId": "io.github.CheeseSolutions.CheeseGit", "status": "migrating" },
          { "name": "CheeseFM", "repo": "https://github.com/CheeseSolutions/CheeseFM", "appId": "io.github.CheeseSolutions.CheeseFM", "status": "migrating" },
          { "name": "CheeseCAD", "repo": "https://github.com/CheeseSolutions/CheeseCAD", "appId": "io.github.CheeseSolutions.CheeseCAD", "status": "migrating" },
          { "name": "NewApp", "repo": "https://github.com/CheeseSolutions/NewApp", "appId": "io.github.CheeseSolutions.NewApp", "status": "migrating" }
        ] }
        """;

    private const string Template = """
        id: @ID@
        sources:
          - url: https://example.test/v@VERSION@/x-@VERSION@-linux-x64.tar.gz
            sha256: '@SHA256_LINUX_X64@'
          - url: https://example.test/v@VERSION@/x-@VERSION@-linux-arm64.tar.gz
            sha256: '@SHA256_LINUX_ARM64@'
        """;

    private readonly string _root = Directory.CreateTempSubdirectory("cheese-flatpak-").FullName;
    private readonly StringWriter _output = new();
    private readonly StringWriter _error = new();
    private readonly FakeRunner _runner;

    /// <summary>owner/repo → template; CheeseCAD has none.</summary>
    private readonly Dictionary<string, string> _templates = new(StringComparer.Ordinal)
    {
        ["CheeseSolutions/CheeseGit"] = Template.Replace("@ID@", GitId, StringComparison.Ordinal),
        ["CheeseSolutions/CheeseFM"] = Template.Replace("@ID@", FmId, StringComparison.Ordinal),
    };

    private string? _liveState;

    /// <summary>ostree repo path → its refs.</summary>
    private readonly Dictionary<string, string> _refs = new(StringComparer.Ordinal);

    public FlatpakTests()
    {
        File.WriteAllText(Path.Combine(_root, "fleet.json"), Fleet);
        _runner = new FakeRunner(_root);
        foreach (var tool in new[] { "gh", "flatpak-builder", "flatpak", "ostree", "gpg" })
        {
            _runner.OnPath.Add(tool);
        }
        _runner.OnCapture = spec => (spec.File, spec.Args[0]) switch
        {
            ("gh", "api") when spec.Args[1] == "repos/CheeseSolutions/NewApp/releases/latest" => (1, ""),
            ("gh", "api") when spec.Args[1].EndsWith("/releases/latest", StringComparison.Ordinal) => (0, """{ "tag_name": "v1.2.0" }"""),
            ("gh", "api") when spec.Args[1].Contains("/contents/packaging/flatpak/", StringComparison.Ordinal) =>
                _templates.TryGetValue(string.Join('/', spec.Args[1].Split('/')[1..3]), out var t) ? (0, t) : (1, ""),
            ("gh", "api") when spec.Args[1].Contains("/releases/tags/", StringComparison.Ordinal) => (0, """
                { "published_at": "2026-12-10T11:00:00Z", "assets": [
                  { "name": "x-1.2.0-linux-x64.tar.gz", "digest": "sha256:aaaa" },
                  { "name": "x-1.2.0-linux-arm64.tar.gz", "digest": "sha256:bbbb" },
                  { "name": "X-linux-x64.AppImage", "digest": "sha256:cccc" } ] }
                """),
            ("curl", _) => _liveState is null ? (22, "") : (0, _liveState),
            ("ostree", "refs") => (0, _refs.GetValueOrDefault(spec.Args[1]["--repo=".Length..], "")),
            _ => null,
        };
        _runner.OnRun = spec =>
        {
            if (spec.File == "gpg" && spec.Args.Contains("--output"))
            {
                File.WriteAllText(Path.Combine(spec.WorkingDirectory, FakeRunner.Value(spec.Args, "--output")), "key");
                return 0;
            }
            return spec.File is "flatpak-builder" or "ostree" or "flatpak" ? 0 : null;
        };
    }

    public void Dispose()
    {
        _output.Dispose();
        _error.Dispose();
        Directory.Delete(_root, recursive: true);
    }

    private int Cheese(params string[] args) =>
        Cli.Run(["flatpak", .. args], new(_root, _output, _error, _runner, TimeProvider.System, Environment: _ => null));

    [Fact]
    public void FillReplacesVersionDateAndChecksums()
    {
        var text = FlatpakCommand.Fill("v@VERSION@ @DATE@ @SHA256_LINUX_X64@ @SHA256_LINUX_ARM64@", "v1.2.0",
            ("2026-12-10", new Dictionary<string, string> { ["x64"] = "aa", ["arm64"] = "bb" }));

        Assert.Equal("v1.2.0 2026-12-10 aa bb", text);
    }

    [Fact]
    public void FillRejectsALeftoverToken()
    {
        var e = Assert.Throws<CommandException>(() => FlatpakCommand.Fill("@SHA256_LINUX_ARM64@", "v1.0.0", ("2026-12-10", new Dictionary<string, string> { ["x64"] = "aa" })));

        Assert.Contains("@SHA256_LINUX_ARM64@", e.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("app/io.github.CheeseSolutions.CheeseGit/x86_64/stable", true)]
    [InlineData("app/io.github.CheeseSolutions.CheeseGit.Debug/x86_64/stable", false)]
    [InlineData("runtime/io.github.CheeseSolutions.CheeseGit.Locale/x86_64/stable", false)]
    [InlineData("runtime/org.freedesktop.Platform/x86_64/26.08", false)]
    public void OnlyAppRefsShip(string flatpakRef, bool shipped) => Assert.Equal(shipped, FlatpakCommand.IsShipped(flatpakRef));

    [Fact]
    public void CheckCountsOnlyAppsWithATemplate()
    {
        _liveState = """{ "apps": { "CheeseFM": "v1.2.0", "CheeseGit": "v1.2.0" } }""";

        Assert.Equal(0, Cheese("check", "--fleet", "fleet.json", "--site", Site));

        Assert.Contains("changed=false", _output.ToString(), StringComparison.Ordinal);
        Assert.Contains("tags=CheeseGit@v1.2.0 CheeseFM@v1.2.0", _output.ToString(), StringComparison.Ordinal);
        // An app without a stable release is noted on stderr: stdout goes to $GITHUB_OUTPUT (key=value lines only).
        Assert.Contains("NewApp: no stable release, skipped", _error.ToString(), StringComparison.Ordinal);
        Assert.All(_output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries), line => Assert.Matches("^[a-z]+=", line));
    }

    [Fact]
    public void BuildFillsEachTemplateAndRunsFlatpakBuilder()
    {
        string? filled = null;
        var onRun = _runner.OnRun;
        _runner.OnRun = spec =>
        {
            if (spec.File == "flatpak-builder" && spec.Args[^1].EndsWith(GitId + ".yml", StringComparison.Ordinal))
            {
                filled = File.ReadAllText(spec.Args[^1]);
            }
            return onRun!(spec);
        };

        Assert.Equal(0, Cheese("build", "--fleet", "fleet.json", "--arch", "aarch64", "--repo", "repo-aarch64"));

        var builds = _runner.Calls.Where(c => c.File == "flatpak-builder").ToList();
        Assert.Equal(2, builds.Count);
        Assert.Contains("aarch64", builds[0].Args);
        Assert.Contains(Path.Combine(_root, "repo-aarch64"), builds[0].Args);
        Assert.Contains("sha256: 'bbbb'", filled, StringComparison.Ordinal);
        Assert.Contains("x-1.2.0-linux-arm64.tar.gz", filled, StringComparison.Ordinal);
        Assert.Contains("CheeseCAD: no packaging/flatpak/io.github.CheeseSolutions.CheeseCAD.yml.in", _output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void BuildRejectsAnUnknownArchitecture()
    {
        Assert.Equal(1, Cheese("build", "--arch", "i386", "--repo", "r"));

        Assert.Contains("unknown architecture i386", _error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void PublishMergesSignsAndWritesTheSite()
    {
        var x64 = Path.Combine(_root, "repo-x86_64");
        var arm = Path.Combine(_root, "repo-aarch64");
        _refs[x64] = $"app/{GitId}/x86_64/stable\napp/{GitId}.Debug/x86_64/stable\napp/{FmId}/x86_64/stable\n";
        _refs[arm] = $"app/{GitId}/aarch64/stable\n";

        Assert.Equal(0, Cheese("publish", "--fleet", "fleet.json", "--site", Site, "--key", Key, "--repo", "repo-x86_64", "--repo", "repo-aarch64", "-o", "site"));

        var pulls = _runner.Calls.Where(c => c.File == "ostree" && c.Args[0] == "pull-local").ToList();
        Assert.Equal(2, pulls.Count);
        Assert.DoesNotContain(pulls, p => p.Args.Any(a => a.Contains(".Debug", StringComparison.Ordinal)));
        var signs = _runner.Calls.Where(c => c.File == "flatpak" && c.Args[0] == "build-sign").ToList();
        Assert.Equal(3, signs.Count);
        Assert.All(signs, s => Assert.Contains($"--gpg-sign={Key}", s.Args));
        Assert.Contains(_runner.Calls, c => c.File == "flatpak" && c.Args[0] == "build-update-repo" && c.Args.Contains($"--gpg-sign={Key}"));

        var site = Path.Combine(_root, "site");
        var repoFile = File.ReadAllText(Path.Combine(site, "cheesesolutions.flatpakrepo"));
        Assert.Contains($"Url={Site}/repo/", repoFile, StringComparison.Ordinal);
        Assert.Contains("GPGKey=" + Convert.ToBase64String("key"u8.ToArray()), repoFile, StringComparison.Ordinal);
        var refFile = File.ReadAllText(Path.Combine(site, GitId + ".flatpakref"));
        Assert.Contains($"Name={GitId}", refFile, StringComparison.Ordinal);
        Assert.Contains("RuntimeRepo=https://dl.flathub.org/repo/flathub.flatpakrepo", refFile, StringComparison.Ordinal);
        Assert.True(File.Exists(Path.Combine(site, FmId + ".flatpakref")));
        Assert.False(File.Exists(Path.Combine(site, "io.github.CheeseSolutions.CheeseCAD.flatpakref")));
        Assert.False(File.Exists(Path.Combine(site, ".key.gpg")));
        Assert.Contains("\"CheeseGit\": \"v1.2.0\"", File.ReadAllText(Path.Combine(site, "state.json")), StringComparison.Ordinal);
        Assert.Contains($"flatpak install --user {Site}/{GitId}.flatpakref", File.ReadAllText(Path.Combine(site, "index.html")), StringComparison.Ordinal);
    }
}
