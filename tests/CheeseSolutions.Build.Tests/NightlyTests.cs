namespace CheeseSolutions.Build.Tests;

public sealed class NightlyTests : IDisposable
{
    private readonly GitRepo _repo = new();

    public void Dispose() => _repo.Dispose();

    private Dictionary<string, string> Nightly(params string[] args)
    {
        Assert.Equal(0, _repo.Cheese(["nightly", .. args]));
        return _repo.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.Split('=', 2))
            .ToDictionary(p => p[0], p => p[1]);
    }

    [Fact]
    public void A_new_commit_is_due_with_the_nightly_version()
    {
        _repo.Tag("v0.8.2");
        _repo.Fragment("new", "added", "Something new.");
        _repo.Commit("feature");

        var o = Nightly();

        Assert.Equal("true", o["due"]);
        Assert.Equal("0.9.0-nightly.20261207", o["version"]);
        Assert.Equal("", o["prune"]);
    }

    [Theory]
    [InlineData("v0.9.0-nightly.20261206")]
    [InlineData("v0.8.2")]
    public void A_head_that_is_already_released_is_not_due(string tag)
    {
        _repo.Tag(tag);

        var o = Nightly();

        Assert.Equal("false", o["due"]);
        Assert.Contains(tag, o["reason"], StringComparison.Ordinal);
    }

    [Fact]
    public void Prunes_beyond_keep_counting_the_new_one()
    {
        for (var day = 1; day <= 4; day++)
        {
            _repo.Commit($"day {day}");
            _repo.Tag($"v0.9.0-nightly.2026120{day}");
        }
        _repo.Tag("v0.8.2-rc.1");
        _repo.Commit("today");

        Assert.Equal("v0.9.0-nightly.20261202 v0.9.0-nightly.20261201", Nightly("--keep", "3")["prune"]);
    }

    [Fact]
    public void Notes_list_the_pending_changes_and_the_commits_since_the_last_tag()
    {
        _repo.Tag("v0.8.2");
        _repo.Fragment("new", "added", "Something new.");
        _repo.Commit("Add something new");

        Nightly("--notes", "notes.md");

        var notes = _repo.Read("notes.md");
        Assert.Contains("### Added\n- Something new.", notes, StringComparison.Ordinal);
        Assert.Contains("## Commits since v0.8.2\n\n- Add something new (`", notes, StringComparison.Ordinal);
        Assert.DoesNotContain("initial", notes, StringComparison.Ordinal);
    }

    [Fact]
    public void Notes_without_any_tag_list_every_commit()
    {
        Nightly("--notes", "notes.md");

        Assert.Contains("## Commits\n\n- initial (`", _repo.Read("notes.md"), StringComparison.Ordinal);
    }

    [Fact]
    public void Changelog_version_is_printed_until_it_is_tagged()
    {
        _repo.Fragment("fix", "fixed");
        _repo.Cheese("changes", "release");
        Assert.Equal("0.0.1\n", _repo.Output);

        Assert.Equal(0, _repo.Cheese("version", "--changelog"));
        Assert.Equal("0.0.1\n", _repo.Output);

        _repo.Tag("v0.0.1");
        Assert.Equal(0, _repo.Cheese("version", "--changelog"));
        Assert.Equal("", _repo.Output);

        Assert.Equal(2, _repo.Cheese("version", "--changelog", "--nightly"));
    }

    [Fact]
    public void Changelog_version_without_a_changelog_is_nothing()
    {
        Assert.Equal(0, _repo.Cheese("version", "--changelog"));
        Assert.Equal("", _repo.Output);
    }
}
