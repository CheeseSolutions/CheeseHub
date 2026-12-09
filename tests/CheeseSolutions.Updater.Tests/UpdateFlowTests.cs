namespace CheeseSolutions.Updater.Tests;

public sealed class UpdateFlowTests
{
    private sealed class State : IUpdateState
    {
        public bool CheckForUpdates { get; set; } = true;

        public string? SkippedVersion { get; set; }

        public string? PendingNotes { get; set; }

        public string? PendingNotesVersion { get; set; }

        public bool? NightlyBuilds { get; set; }

        public int Saves { get; private set; }

        public void Save() => Saves++;
    }

    private sealed class Service(UpdateMode mode, AvailableUpdate? update, Exception? failure = null) : IUpdateService
    {
        public UpdateMode Mode => mode;

        public int Checks { get; private set; }

        public Task<AvailableUpdate?> CheckAsync(CancellationToken ct = default)
        {
            Checks++;
            return failure is null ? Task.FromResult(update) : Task.FromException<AvailableUpdate?>(failure);
        }

        public Task DownloadAsync(AvailableUpdate update, Action<int> progress, CancellationToken ct = default)
        {
            progress(50);
            progress(150);
            return Task.CompletedTask;
        }

        public void ApplyAndRestart(AvailableUpdate update) { }

        public void ApplyOnExit(AvailableUpdate update) { }
    }

    private static readonly AvailableUpdate Update = new("1.1.0", "- New", "https://example.org");

    [Fact]
    public async Task Start_offers_a_new_version()
    {
        var flow = new UpdateFlow(new Service(UpdateMode.InApp, Update), new State(), "1.0.0");
        Assert.Equal(Update, await flow.CheckOnStartAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Start_leaves_out_a_skipped_version_but_check_now_offers_it()
    {
        var flow = new UpdateFlow(new Service(UpdateMode.InApp, Update), new State { SkippedVersion = "1.1.0" }, "1.0.0");
        Assert.Null(await flow.CheckOnStartAsync(TestContext.Current.CancellationToken));
        Assert.Equal(Update, await flow.CheckNowAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Start_does_not_check_when_turned_off_or_without_an_updater()
    {
        var off = new Service(UpdateMode.InApp, Update);
        Assert.Null(await new UpdateFlow(off, new State { CheckForUpdates = false }, "1.0.0").CheckOnStartAsync(TestContext.Current.CancellationToken));
        var none = new Service(UpdateMode.None, Update);
        Assert.Null(await new UpdateFlow(none, new State(), "1.0.0").CheckOnStartAsync(TestContext.Current.CancellationToken));
        Assert.Equal(0, off.Checks + none.Checks);
    }

    [Fact]
    public async Task Start_is_quiet_offline_but_check_now_reports_it()
    {
        var flow = new UpdateFlow(new Service(UpdateMode.NoticeOnly, null, new HttpRequestException("offline")), new State(), "1.0.0");
        Assert.Null(await flow.CheckOnStartAsync(TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<HttpRequestException>(() => flow.CheckNowAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Download_keeps_the_notes_for_whats_new_and_clamps_progress()
    {
        var state = new State();
        var seen = new List<int>();
        await new UpdateFlow(new Service(UpdateMode.InApp, Update), state, "1.0.0").DownloadAsync(Update, seen.Add, TestContext.Current.CancellationToken);
        Assert.Equal([50, 100], seen);
        Assert.Equal(("- New", "1.1.0"), (state.PendingNotes, state.PendingNotesVersion));
        Assert.Equal(1, state.Saves);
    }

    [Fact]
    public void Skip_remembers_the_version()
    {
        var state = new State();
        new UpdateFlow(new Service(UpdateMode.InApp, Update), state, "1.0.0").Skip(Update);
        Assert.Equal("1.1.0", state.SkippedVersion);
        Assert.Equal(1, state.Saves);
    }

    [Fact]
    public void Whats_new_shows_once_in_the_new_version()
    {
        var state = new State { PendingNotes = "- New", PendingNotesVersion = "1.1.0" };
        var flow = new UpdateFlow(new Service(UpdateMode.InApp, null), state, "1.1.0");
        Assert.Equal(("1.1.0", "- New"), flow.TakeWhatsNew());
        Assert.Null(flow.TakeWhatsNew());
    }

    [Fact]
    public void Whats_new_waits_while_the_update_is_still_pending()
    {
        var state = new State { PendingNotes = "- New", PendingNotesVersion = "1.1.0" };
        Assert.Null(new UpdateFlow(new Service(UpdateMode.InApp, null), state, "1.0.0").TakeWhatsNew());
        Assert.Equal("1.1.0", state.PendingNotesVersion);
    }

    [Fact]
    public void Stale_notes_are_dropped()
    {
        var state = new State { PendingNotes = "- Old", PendingNotesVersion = "1.1.0" };
        Assert.Null(new UpdateFlow(new Service(UpdateMode.InApp, null), state, "1.2.0").TakeWhatsNew());
        Assert.Null(state.PendingNotesVersion);
    }
}
