using CheeseSolutions.Build.Doctor;
using CheeseSolutions.Build.Readme;
using CheeseSolutions.Build.Sync;

namespace CheeseSolutions.Build.Tests;

/// <summary>cheese sync and cheese readme: they write what doctor checks, and --check only reports.</summary>
public sealed class SyncReadmeTests : IDisposable
{
    private readonly AppRepo _repo = new();
    private readonly StringWriter _output = new();
    private readonly StringWriter _error = new();

    public void Dispose()
    {
        _output.Dispose();
        _error.Dispose();
        _repo.Dispose();
    }

    private int Cheese(params string[] args) => Cli.Run(args, new(_repo.Root, _output, _error, new FakeRunner(_repo.Root), TimeProvider.System));

    [Fact]
    public void Sync_on_a_conforming_repo_changes_nothing()
    {
        Assert.Equal(0, Cheese("sync", "--check"));
        Assert.Equal(0, Cheese("sync"));
        Assert.Equal(12, _output.ToString().Split('\n').Count(l => l.StartsWith("unchanged", StringComparison.Ordinal)) / 2);
    }

    [Fact]
    public void Sync_writes_changed_and_missing_files_and_doctor_is_then_clean()
    {
        _repo.Write(".editorconfig", "root = true\n# a local change\n");
        _repo.Delete("SECURITY.md");
        _repo.Write("CONTRIBUTING.md", "# Contributing to something else\n");
        Assert.Equal(["managed-file:.editorconfig", "community-file:CONTRIBUTING.md", "community-file:SECURITY.md"], _repo.WarningIds());

        Assert.Equal(1, Cheese("sync", "--check"));
        Assert.Equal("root = true\n# a local change\n", _repo.Read(".editorconfig"));
        Assert.Contains("run cheese sync", _error.ToString(), StringComparison.Ordinal);

        Assert.Equal(0, Cheese("sync"));
        Assert.Contains("written    .editorconfig", _output.ToString(), StringComparison.Ordinal);
        Assert.Contains("CheeseTest", _repo.Read("SECURITY.md"), StringComparison.Ordinal);
        Assert.Empty(_repo.WarningIds());
    }

    [Fact]
    public void A_missing_fragment_folder_keeper_is_reported_and_synced()
    {
        _repo.Delete("changes/unreleased/.gitkeep");
        Assert.Equal(["managed-file:changes/unreleased/.gitkeep"], _repo.WarningIds());

        Assert.Equal(0, Cheese("sync"));
        Assert.Equal("", _repo.Read("changes/unreleased/.gitkeep"));
        Assert.Empty(_repo.WarningIds());
    }

    [Fact]
    public void Sync_leaves_an_excepted_file_alone()
    {
        _repo.Write(".gitattributes", "* text=auto\n");
        _repo.Write("cheese.json", """{ "exceptions": { "managed-file:.gitattributes": "LFS rules this app needs." } }""");

        Assert.Equal(0, Cheese("sync", "--check"));
        Assert.Contains("skipped    .gitattributes (exception: LFS rules this app needs.)", _output.ToString(), StringComparison.Ordinal);
        Assert.Equal("* text=auto\n", _repo.Read(".gitattributes"));
    }

    [Fact]
    public void Sync_needs_the_app_name_for_community_files()
    {
        _repo.Write("Directory.Build.props", """<Project><Import Project="Sdk.props" Sdk="CheeseSolutions.Sdk" /></Project>""");

        Assert.Equal(1, Cheese("sync"));
        Assert.Contains("CheeseAppName", _error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Readme_regenerates_only_the_blocks()
    {
        var readme = _repo.Read("README.md").Replace("## Features\n", "## Features\n- Own text stays.\n", StringComparison.Ordinal);
        _repo.Write("README.md", readme.Replace("Not yet: there are no releases", "Stale text", StringComparison.Ordinal));
        Assert.Equal(["readme-block:install"], _repo.WarningIds());

        Assert.Equal(1, Cheese("readme", "--check"));
        Assert.Equal(0, Cheese("readme"));

        Assert.Equal(readme, _repo.Read("README.md"));
        Assert.Empty(_repo.WarningIds());
    }

    [Fact]
    public void Readme_does_not_add_a_missing_block()
    {
        var readme = _repo.Read("README.md");
        var start = readme.IndexOf("<!-- cheese:footer -->", StringComparison.Ordinal);
        var end = readme.IndexOf("<!-- /cheese:footer -->\n", StringComparison.Ordinal) + "<!-- /cheese:footer -->\n".Length;
        _repo.Write("README.md", readme.Remove(start, end - start));

        Assert.Equal(["readme-block:footer"], _repo.WarningIds());
        Assert.Equal(1, Cheese("readme"));
        Assert.Contains("<!-- cheese:footer -->", _error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Missing_and_misplaced_standard_headings_are_reported()
    {
        var readme = _repo.Read("README.md").Replace("## Screenshots\n", "", StringComparison.Ordinal).Replace("## License\n", "", StringComparison.Ordinal);
        _repo.Write("README.md", "## License\n" + readme);

        var finding = Assert.Single(_repo.Doctor().Warnings);
        Assert.Equal("readme-sections", finding.Id);
        Assert.Contains("Screenshots, License (out of order)", finding.Message, StringComparison.Ordinal);
    }

    private static ReadmeInputs Inputs(bool released = true, bool nightly = false, string[]? rids = null, Dictionary<string, string>? channels = null) =>
        new("CheeseTest", "CheeseSolutions/CheeseTest", rids ?? [.. CheeseJson.DefaultRids], channels ?? [], released, nightly);

    private static string Render(ReadmeInputs inputs) => ReadmeBlocks.Render(AppRepo.StandardReadme, inputs).Text;

    [Fact]
    public void Before_the_first_release_install_says_not_yet_and_there_is_no_release_badge()
    {
        var text = Render(Inputs(released: false));

        Assert.Contains("Not yet: there are no releases.", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Latest release", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Nightly", text, StringComparison.Ordinal);
    }

    [Fact]
    public void A_released_app_gets_the_download_table_in_the_standard_order()
    {
        var text = Render(Inputs());

        Assert.Contains("[![Latest release]", text, StringComparison.Ordinal);
        Assert.Contains("""
            | Windows | Setup.exe (per user, no admin) | Portable zip. winget: not yet |
            | macOS | .dmg | .pkg, zip. Homebrew: not yet |
            | Linux | AppImage | .deb, .rpm, tar.gz. Flatpak, AUR and the apt/dnf repo: not yet |
            """, text, StringComparison.Ordinal);
        Assert.Contains("platforms-Linux%20%7C%20Windows%20%7C%20macOS", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Live_channels_are_recommended_and_dropped_from_not_yet()
    {
        var text = Render(Inputs(rids: ["win-x64", "linux-x64"], channels: new() { ["winget"] = "CheeseSolutions.CheeseTest", ["aur"] = "cheesetest-bin" }));

        Assert.Contains("| Windows | `winget install CheeseSolutions.CheeseTest` or Setup.exe (per user, no admin) | Portable zip |", text, StringComparison.Ordinal);
        Assert.Contains("| Linux | AppImage | AUR `cheesetest-bin`, .deb, .rpm, tar.gz. Flatpak and the apt/dnf repo: not yet |", text, StringComparison.Ordinal);
        Assert.DoesNotContain("| macOS |", text, StringComparison.Ordinal);
        Assert.Contains("![Platforms: Linux | Windows]", text, StringComparison.Ordinal);
    }

    [Fact]
    public void The_apt_channel_links_the_packages_site()
    {
        var text = Render(Inputs(rids: ["linux-x64"], channels: new() { ["apt"] = "cheesetest" }));

        Assert.Contains("| Linux | AppImage | [apt/dnf repo](https://cheesesolutions.github.io/packages/) (`cheesetest`), .deb, .rpm, tar.gz. Flatpak and AUR: not yet |", text, StringComparison.Ordinal);
    }

    [Fact]
    public void The_flatpak_channel_links_its_flatpakref()
    {
        var text = Render(Inputs(rids: ["linux-x64"], channels: new() { ["flatpak"] = "io.github.CheeseSolutions.CheeseTest" }));

        Assert.Contains("| Linux | [Flatpak](https://cheesesolutions.github.io/flatpak/io.github.CheeseSolutions.CheeseTest.flatpakref) (`io.github.CheeseSolutions.CheeseTest`) or AppImage | .deb, .rpm, tar.gz. AUR and the apt/dnf repo: not yet |", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Nightly_workflow_adds_the_nightly_badge_and_line()
    {
        var text = Render(Inputs(nightly: true));

        Assert.Contains("[![Nightly]", text, StringComparison.Ordinal);
        Assert.Contains("Nightly builds: the pre-releases", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Indented_blocks_keep_their_indentation() =>
        Assert.Contains("\n  [![CI](https://img.shields.io/github/actions/workflow/status/CheeseSolutions/CheeseTest/ci.yml", Render(Inputs()), StringComparison.Ordinal);

    [Fact]
    public void Readme_reads_app_repo_and_a_stable_tag()
    {
        using var git = new GitRepo();
        foreach (var file in Directory.EnumerateFiles(_repo.Root, "*", SearchOption.AllDirectories))
        {
            git.Write(Path.GetRelativePath(_repo.Root, file), File.ReadAllText(file));
        }
        git.Write("cheese.json", """{ "app": { "repo": "someone/fork" } }""");
        git.Commit("app");
        var (before, _) = ReadmeInputs.For(new Repo(git.Root), CheeseJson.LoadOrThrow(git.Root));
        git.Tag("v1.0.0-nightly.20261207");
        var (nightlyOnly, _) = ReadmeInputs.For(new Repo(git.Root), CheeseJson.LoadOrThrow(git.Root));
        git.Tag("v1.0.0");
        var (after, _) = ReadmeInputs.For(new Repo(git.Root), CheeseJson.LoadOrThrow(git.Root));

        Assert.Equal("someone/fork", before!.Repo);
        Assert.False(before.Released);
        Assert.False(nightlyOnly!.Released);
        Assert.True(after!.Released);
    }

    [Fact]
    public void The_apt_and_flatpak_repos_are_live_channels_by_default()
    {
        _repo.Write("cheese.json", """{ "app": { "id": "io.github.CheeseSolutions.CheeseTest" }, "channels": { "winget": "CheeseSolutions.CheeseTest" } }""");
        var repo = new Repo(_repo.Root);

        Assert.Equal(new Dictionary<string, string> { ["apt"] = "cheesetest", ["winget"] = "CheeseSolutions.CheeseTest" },
            CheeseJson.LoadOrThrow(_repo.Root).LiveChannels(repo, "CheeseTest"));

        _repo.Write("packaging/flatpak/io.github.CheeseSolutions.CheeseTest.yml.in", "app-id: x");
        _repo.Write("cheese.json", """{ "app": { "id": "io.github.CheeseSolutions.CheeseTest", "linuxName": "cheese-test" } }""");
        Assert.Equal(new Dictionary<string, string> { ["apt"] = "cheese-test", ["flatpak"] = "io.github.CheeseSolutions.CheeseTest" },
            CheeseJson.LoadOrThrow(_repo.Root).LiveChannels(repo, "CheeseTest"));

        _repo.Write("cheese.json", """{ "app": { "id": "io.github.CheeseSolutions.CheeseTest" }, "channels": { "apt": "", "flatpak": "" } }""");
        Assert.Empty(CheeseJson.LoadOrThrow(_repo.Root).LiveChannels(repo, "CheeseTest"));
    }

    [Theory]
    [InlineData("""{ "app": { "repo": "no-slash" } }""", "owner/name")]
    [InlineData("""{ "channels": { "snap": "cheesetest" } }""", "unknown channel \"snap\"")]
    [InlineData("""{ "channels": { "winget": "" } }""", "needs its id")]
    public void Bad_readme_fields_in_cheese_json_are_reported(string json, string message)
    {
        _repo.Write("cheese.json", json);
        var (manifest, problem) = CheeseJson.Load(new Repo(_repo.Root));

        Assert.Null(manifest);
        Assert.Contains(message, problem, StringComparison.Ordinal);
    }
}
