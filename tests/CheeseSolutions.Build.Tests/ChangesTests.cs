using CheeseSolutions.Build.Changes;

namespace CheeseSolutions.Build.Tests;

public sealed class SemVerTests
{
    [Theory]
    [InlineData("1.2.3", true)]
    [InlineData("0.9.0-nightly.20261207", true)]
    [InlineData("1.2", false)]
    [InlineData("01.2.3", false)]
    [InlineData("1.2.3-", false)]
    [InlineData("1.2.3-a..b", false)]
    public void Parses_only_semver(string text, bool valid) => Assert.Equal(valid, SemVer.Parse(text) is not null);

    [Fact]
    public void Orders_prereleases_by_semver_rules()
    {
        string[] sorted = ["0.9.0-nightly.20261207", "0.9.0-nightly.20261207.2", "0.9.0-nightly.20261208", "0.9.0", "0.10.0"];

        Assert.Equal(sorted, sorted.Reverse().Select(s => SemVer.Parse(s)!).Order().Select(v => v.ToString()));
    }

    [Theory]
    [InlineData("0.8.2", "Major", "0.9.0")]
    [InlineData("1.4.2", "Major", "2.0.0")]
    [InlineData("1.4.2", "Minor", "1.5.0")]
    [InlineData("1.4.2", "Patch", "1.4.3")]
    public void Bumps_with_breaking_as_minor_before_1_0(string from, string bump, string to) =>
        Assert.Equal(to, SemVer.Parse(from)!.Bump(Enum.Parse<Bump>(bump)).ToString());
}

public sealed class FragmentTests
{
    [Fact]
    public void Wrapped_first_paragraph_is_the_summary_and_the_rest_is_detail()
    {
        var f = Fragment.Parse("gpl", """
            ---
            type: changed   # a comment
            breaking: true
            ---
            CheeseGit is now licensed under the GPL
            (previously MIT).

            Versions up to 0.8.2 stay
            available under MIT.

            Second detail paragraph.
            """);

        Assert.Equal(new Fragment("gpl", "changed", true, "CheeseGit is now licensed under the GPL (previously MIT).",
            "Versions up to 0.8.2 stay\navailable under MIT.\n\nSecond detail paragraph."), f);
        Assert.Equal(Bump.Major, f.Bump);
    }

    [Theory]
    [InlineData("type: fixed\n", "no front matter", "must start")]
    [InlineData("---\ntype: fixd\n---\nText\n", "bad type", "type 'fixd'")]
    [InlineData("---\ntype: fixed\nbreakng: true\n---\nText\n", "typo in a key", "unknown front matter key 'breakng'")]
    [InlineData("---\nbreaking: false\n---\nText\n", "no type", "no type")]
    [InlineData("---\ntype: fixed\n---\n\n", "no text", "no entry text")]
    [InlineData("---\ntype: fixed\nText\n", "unclosed", "no closing")]
    public void Malformed_fragments_name_the_file_and_the_problem(string text, string why, string message)
    {
        var e = Assert.Throws<CommandException>(() => Fragment.Parse("x", text));

        Assert.Contains("changes/unreleased/x.md", e.Message, StringComparison.Ordinal);
        Assert.True(e.Message.Contains(message, StringComparison.Ordinal), $"{why}: {e.Message}");
    }

    [Theory]
    [InlineData(new[] { "fixed", "security" }, "Patch")]
    [InlineData(new[] { "fixed", "deprecated" }, "Minor")]
    [InlineData(new[] { "removed" }, "Minor")]
    public void Bump_is_the_largest_any_fragment_asks_for(string[] types, string bump) =>
        Assert.Equal(Enum.Parse<Bump>(bump), Fragment.BumpFor([.. types.Select((t, i) => new Fragment($"f{i}", t, false, "S", null))]));
}

public sealed class ChangelogTests
{
    private static readonly IReadOnlyList<Fragment> Fragments =
    [
        new("z-fix", "fixed", false, "A crash is fixed.", null),
        new("b-new", "added", false, "Something new.", "More about it.\nOn two lines."),
        new("a-new", "added", false, "Another new thing.", null),
        new("c-new", "added", false, "A third thing.", null),
        new("break", "changed", true, "The old format is gone.", null),
    ];

    [Fact]
    public void Notes_group_by_type_in_keep_a_changelog_order_with_breaking_first() =>
        Assert.Equal("""
            ### Added
            - Another new thing.
            - Something new.

              More about it.
              On two lines.

            - A third thing.

            ### Changed
            - **Breaking:** The old format is gone.

            ### Fixed
            - A crash is fixed.

            """.Replace("\r\n", "\n", StringComparison.Ordinal), Changelog.Notes(Fragments));

    [Fact]
    public void New_sections_go_on_top_below_the_header()
    {
        var first = Changelog.Prepend(null, new(0, 9, 0), new(2026, 12, 7), "### Fixed\n- One.\n");
        var second = Changelog.Prepend(first, new(0, 10, 0), new(2026, 12, 20), "### Added\n- Two.\n");

        Assert.StartsWith("# Changelog\n", second, StringComparison.Ordinal);
        Assert.Equal([new(0, 10, 0), new(0, 9, 0)], Changelog.Versions(second));
        Assert.Contains("## [0.10.0] - 2026-12-20\n\n### Added\n- Two.\n\n## [0.9.0] - 2026-12-07\n\n### Fixed\n- One.\n", second, StringComparison.Ordinal);
        Assert.Equal("### Added\n- Two.\n", Changelog.NotesOf(second, null));
        Assert.Equal("### Fixed\n- One.\n", Changelog.NotesOf(second, new(0, 9, 0)));
    }

    [Fact]
    public void A_version_gets_one_section()
    {
        var text = Changelog.Prepend(null, new(1, 0, 0), new(2026, 12, 7), "x\n");

        Assert.Throws<CommandException>(() => Changelog.Prepend(text, new(1, 0, 0), new(2026, 12, 7), "x\n"));
    }
}

public sealed class ChangesCommandTests : IDisposable
{
    private readonly GitRepo _repo = new();

    public void Dispose() => _repo.Dispose();

    [Fact]
    public void Next_version_bumps_the_latest_stable_tag_and_ignores_prereleases_and_other_tags()
    {
        _repo.Tag("v0.8.2");
        _repo.Tag("v0.9.0-nightly.20261201");
        _repo.Tag("nightly-old");
        _repo.Fragment("fix", "fixed");

        Assert.Equal(0, _repo.Cheese("version"));
        Assert.Equal("0.8.3\n", _repo.Output);

        _repo.Fragment("new", "added");
        _repo.Cheese("version");
        Assert.Equal("0.9.0\n", _repo.Output);
    }

    [Fact]
    public void First_version_starts_from_zero() =>
        Assert.Equal((0, "0.0.1\n"), (_repo.Cheese("version"), _repo.Output));

    [Fact]
    public void Nightly_takes_the_date_and_a_counter_for_a_second_run()
    {
        _repo.Tag("v0.8.2");
        _repo.Fragment("new", "added");

        _repo.Cheese("version", "--nightly");
        Assert.Equal("0.9.0-nightly.20261207\n", _repo.Output);

        _repo.Tag("v0.9.0-nightly.20261207");
        _repo.Cheese("version", "--nightly");
        Assert.Equal("0.9.0-nightly.20261207.2\n", _repo.Output);
    }

    [Fact]
    public void Release_writes_the_changelog_deletes_the_fragments_and_prints_the_version()
    {
        _repo.Tag("v0.8.2");
        _repo.Fragment("fix", "fixed", "A crash is fixed.");
        _repo.Fragment("new", "added", "Something new.");
        _repo.Write("changes/unreleased/.gitkeep", "");

        Assert.Equal(0, _repo.Cheese("changes", "release"));

        Assert.Equal("0.9.0\n", _repo.Output);
        Assert.Contains("## [0.9.0] - 2026-12-07\n\n### Added\n- Something new.\n\n### Fixed\n- A crash is fixed.\n", _repo.Read("CHANGELOG.md"), StringComparison.Ordinal);
        Assert.False(_repo.Exists("changes/unreleased/fix.md"));
        Assert.True(_repo.Exists("changes/unreleased/.gitkeep"));

        Assert.Equal(0, _repo.Cheese("changes", "notes"));
        Assert.Equal("### Added\n- Something new.\n\n### Fixed\n- A crash is fixed.\n", _repo.Output);
    }

    [Fact]
    public void Release_keeps_the_fragment_folder_when_it_consumes_every_fragment()
    {
        _repo.Tag("v0.8.2");
        _repo.Fragment("fix", "fixed", "A crash is fixed."); // and no .gitkeep, as in an app that predates it

        Assert.Equal(0, _repo.Cheese("changes", "release"));

        Assert.False(_repo.Exists("changes/unreleased/fix.md"));
        Assert.True(_repo.Exists("changes/unreleased/.gitkeep"));
    }

    [Fact]
    public void Release_override_must_be_above_the_latest_release()
    {
        _repo.Tag("v0.8.2");
        _repo.Fragment("fix", "fixed");

        Assert.Equal(1, _repo.Cheese("changes", "release", "--version", "0.8.2"));
        Assert.Contains("not above the latest release, 0.8.2", _repo.Error, StringComparison.Ordinal);
        Assert.Equal(1, _repo.Cheese("changes", "release", "--version", "1.0.0-rc.1"));

        Assert.Equal(0, _repo.Cheese("changes", "release", "--version", "v1.0.0", "--date", "2027-01-02"));
        Assert.Contains("## [1.0.0] - 2027-01-02", _repo.Read("CHANGELOG.md"), StringComparison.Ordinal);
    }

    [Fact]
    public void Release_without_fragments_needs_a_version()
    {
        Assert.Equal(1, _repo.Cheese("changes", "release"));
        Assert.False(_repo.Exists("CHANGELOG.md"));

        Assert.Equal(0, _repo.Cheese("changes", "release", "--version", "0.1.0"));
        Assert.Contains("No user-visible changes.", _repo.Read("CHANGELOG.md"), StringComparison.Ordinal);
    }

    [Fact]
    public void Release_stops_before_writing_when_a_fragment_is_malformed()
    {
        _repo.Fragment("ok", "fixed");
        _repo.Write("changes/unreleased/bad.md", "no front matter\n");

        Assert.Equal(1, _repo.Cheese("changes", "release"));
        Assert.Contains("changes/unreleased/bad.md", _repo.Error, StringComparison.Ordinal);
        Assert.True(_repo.Exists("changes/unreleased/ok.md"));
        Assert.False(_repo.Exists("CHANGELOG.md"));
    }

    [Fact]
    public void Check_needs_a_fragment_when_src_changed()
    {
        var baseSha = _repo.Git("rev-parse", "HEAD").Trim();
        _repo.Write("src/App/Program.cs", "// changed\n");
        _repo.Commit("change src");

        Assert.Equal(1, _repo.Cheese("changes", "check", "--base", baseSha));
        Assert.Contains("no fragment was added", _repo.Error, StringComparison.Ordinal);
        Assert.Equal(0, _repo.Cheese("changes", "check", "--base", baseSha, "--skip"));

        _repo.Fragment("change", "fixed");
        _repo.Commit("fragment");
        Assert.Equal(0, _repo.Cheese("changes", "check", "--base", baseSha));
    }

    [Fact]
    public void Check_passes_without_src_changes_but_still_parses_fragments()
    {
        var baseSha = _repo.Git("rev-parse", "HEAD").Trim();
        _repo.Write("README.md", "docs\n");
        _repo.Commit("docs");

        Assert.Equal(0, _repo.Cheese("changes", "check", "--base", baseSha));

        _repo.Write("changes/unreleased/bad.md", "---\ntype: nope\n---\nx\n");
        Assert.Equal(1, _repo.Cheese("changes", "check", "--base", baseSha, "--skip"));
    }

    [Fact]
    public void Add_writes_a_fragment_with_a_slug_from_the_summary()
    {
        Assert.Equal(0, _repo.Cheese("changes", "add", "--type", "fixed", "--summary", "Fix the crash on start, when offline.", "--breaking"));

        Assert.Equal("changes/unreleased/fix-the-crash-on-start-when.md\n", _repo.Output);
        Assert.Equal("---\ntype: fixed\nbreaking: true\n---\nFix the crash on start, when offline.\n", _repo.Read("changes/unreleased/fix-the-crash-on-start-when.md"));

        Assert.Equal(1, _repo.Cheese("changes", "add", "--type", "fixed", "--summary", "Fix the crash on start, when offline."));
        Assert.Equal(2, _repo.Cheese("changes", "add", "--type", "bugfix", "--summary", "x"));
        Assert.Equal(2, _repo.Cheese("changes", "add", "--summary", "x"));
    }

    [Fact]
    public void Preview_prints_the_pending_notes()
    {
        _repo.Cheese("changes", "preview");
        Assert.Equal("No pending changes.\n", _repo.Output);

        _repo.Fragment("new", "added", "Something new.");
        _repo.Cheese("changes", "preview");
        Assert.Equal("### Added\n- Something new.\n", _repo.Output);
    }
}
