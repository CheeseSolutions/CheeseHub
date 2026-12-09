using Avalonia.Headless.XUnit;
using CheeseSolutions.Avalonia.Updates;
using CheeseSolutions.Updater;

namespace CheeseSolutions.Avalonia.Tests;

public sealed class UpdateBannerTests
{
    private static readonly AvailableUpdate Next = new("1.3.0", "## New\n- **Faster** start", "https://example.invalid/r/1.3.0");

    private sealed class FakeService(UpdateMode mode) : IUpdateService
    {
        public AvailableUpdate? Offer { get; set; } = Next;
        public Exception? CheckFails { get; set; }
        public List<string> Calls { get; } = [];
        public UpdateMode Mode => mode;

        public Task<AvailableUpdate?> CheckAsync(CancellationToken ct = default) =>
            CheckFails is { } e ? Task.FromException<AvailableUpdate?>(e) : Task.FromResult(Offer);

        public Task DownloadAsync(AvailableUpdate update, Action<int> progress, CancellationToken ct = default)
        {
            Calls.Add("download " + update.Version);
            progress(50);
            return Task.CompletedTask;
        }

        public Exception? ApplyFails { get; set; }

        public void ApplyAndRestart(AvailableUpdate update)
        {
            if (ApplyFails is { } e) throw e;
            Calls.Add("restart " + update.Version);
        }

        public void ApplyOnExit(AvailableUpdate update) => Calls.Add("on exit " + update.Version);
    }

    private sealed class FakeState : IUpdateState
    {
        public bool CheckForUpdates { get; set; } = true;
        public string? SkippedVersion { get; set; }
        public string? PendingNotes { get; set; }
        public string? PendingNotesVersion { get; set; }
        public bool? NightlyBuilds { get; set; }
        public int Saves { get; private set; }

        public void Save() => Saves++;
    }

    private sealed class FakeHost : IUpdateHost
    {
        public bool CanRestart { get; set; } = true;
        public bool PrepareSays { get; set; } = true;
        public List<string> Log { get; } = [];
        public bool CanRestartNow => CanRestart;

        public Task<bool> PrepareRestartAsync()
        {
            Log.Add("prepare");
            return Task.FromResult(PrepareSays);
        }

        public void Notify(string message) => Log.Add(message);

        public void RestartFailed() => Log.Add("failed");

        public Task OpenUrlAsync(string url)
        {
            Log.Add("open " + url);
            return Task.CompletedTask;
        }
    }

    private static (UpdateBannerViewModel Model, FakeService Service, FakeState State, FakeHost Host) Make(
        UpdateMode mode = UpdateMode.InApp, string version = "1.2.0")
    {
        var service = new FakeService(mode);
        var state = new FakeState();
        var host = new FakeHost();
        var model = new UpdateBannerViewModel(new UpdaterOptions("CheeseFM", "CheeseSolutions/CheeseFM", version),
            new UpdateFlow(service, state, version), host);
        return (model, service, state, host);
    }

    [AvaloniaFact]
    public async Task Start_offers_the_update_and_the_banner_shows_it()
    {
        var (model, _, _, _) = Make();
        var banner = new UpdateBanner { DataContext = model };
        Assert.False(banner.IsVisible);
        await model.CheckOnStartAsync();
        Assert.True(banner.IsVisible);
        Assert.Equal("CheeseFM 1.3.0 is available", banner.Parts.Text.Text);
        Assert.True(banner.Parts.WhenIQuit.IsVisible);
        Assert.True(banner.Parts.RestartNow.IsVisible);
        Assert.False(banner.Parts.ReleaseNotes.IsVisible);
    }

    [AvaloniaFact]
    public async Task A_skipped_version_is_not_offered_at_start_but_a_manual_check_finds_it()
    {
        var (model, _, state, _) = Make();
        await model.CheckOnStartAsync();
        model.SkipCommand.Execute(null);
        Assert.Equal("1.3.0", state.SkippedVersion);
        Assert.False(model.ShowBanner);
        await model.CheckOnStartAsync();
        Assert.False(model.ShowBanner);
        await model.CheckNowCommand.ExecuteAsync();
        Assert.True(model.ShowBanner);
        Assert.Equal("CheeseFM 1.3.0 is available.", model.StatusText);
    }

    [AvaloniaFact]
    public async Task When_I_quit_downloads_and_installs_on_exit()
    {
        var (model, service, state, host) = Make();
        await model.CheckOnStartAsync();
        await model.WhenIQuitCommand.ExecuteAsync();
        Assert.Equal(["download 1.3.0", "on exit 1.3.0"], service.Calls);
        Assert.False(model.ShowBanner);
        Assert.True(model.ReadyOnExit);
        Assert.Equal("The update installs when you quit CheeseFM.", model.StatusText);
        Assert.Equal("1.3.0", state.PendingNotesVersion);
        Assert.Contains("CheeseFM 1.3.0 installs when you quit CheeseFM.", host.Log);
    }

    [AvaloniaFact]
    public async Task Restart_now_prepares_first_and_the_host_can_cancel()
    {
        var (model, service, _, host) = Make();
        await model.CheckOnStartAsync();
        host.PrepareSays = false;
        await model.RestartNowCommand.ExecuteAsync();
        Assert.Equal(["download 1.3.0"], service.Calls);
        host.PrepareSays = true;
        await model.RestartNowCommand.ExecuteAsync();
        Assert.Equal("restart 1.3.0", service.Calls[^1]);
        Assert.Equal(2, host.Log.Count(l => l == "prepare"));
    }

    [AvaloniaFact]
    public async Task The_host_can_withhold_restart_now()
    {
        var (model, service, _, host) = Make();
        var banner = new UpdateBanner { DataContext = model };
        await model.CheckOnStartAsync();
        host.CanRestart = false;
        model.RestartConditionsChanged();
        Assert.False(banner.Parts.RestartNow.IsVisible);
        Assert.False(model.RestartNowCommand.CanExecute(null));
        await model.RestartNowCommand.ExecuteAsync();
        Assert.Empty(service.Calls);
    }

    [AvaloniaFact]
    public async Task Package_manager_installs_get_the_release_notes_link()
    {
        var (model, service, _, host) = Make(UpdateMode.NoticeOnly);
        var banner = new UpdateBanner { DataContext = model };
        await model.CheckOnStartAsync();
        Assert.False(banner.Parts.WhenIQuit.IsVisible);
        Assert.False(banner.Parts.RestartNow.IsVisible);
        Assert.True(banner.Parts.ReleaseNotes.IsVisible);
        model.OpenReleasePageCommand.Execute(null);
        Assert.Contains("open https://example.invalid/r/1.3.0", host.Log);
        await model.WhenIQuitCommand.ExecuteAsync();
        Assert.Empty(service.Calls);
    }

    [AvaloniaFact]
    public async Task A_failed_check_says_why()
    {
        var (model, service, _, _) = Make();
        service.CheckFails = new HttpRequestException("offline");
        await model.CheckOnStartAsync();
        Assert.False(model.ShowBanner);
        await model.CheckNowCommand.ExecuteAsync();
        Assert.Equal("Could not check for updates: offline", model.StatusText);
        service.CheckFails = null;
        service.Offer = null;
        await model.CheckNowCommand.ExecuteAsync();
        Assert.Equal("CheeseFM 1.2.0 is up to date.", model.StatusText);
    }

    [AvaloniaFact]
    public void Settings_are_stored_and_nightlies_follow_the_install()
    {
        var (model, _, state, _) = Make(version: "1.2.0-nightly.20261209");
        Assert.True(model.NightlyBuilds);
        model.NightlyBuilds = false;
        Assert.False(state.NightlyBuilds);
        model.CheckOnStart = false;
        Assert.False(state.CheckForUpdates);
        Assert.Equal(2, state.Saves);
        Assert.False(Make().Model.NightlyBuilds);
    }

    [AvaloniaFact]
    public void Whats_new_shows_once_after_the_update()
    {
        var (model, _, state, _) = Make(version: "1.3.0");
        state.PendingNotes = Next.NotesMarkdown;
        state.PendingNotesVersion = "1.3.0";
        var view = new WhatsNewView { DataContext = model };
        Assert.False(view.IsVisible);
        model.ShowWhatsNewIfUpdated();
        Assert.True(view.IsVisible);
        Assert.Equal("What's new in 1.3.0", view.Parts.Title.Text);
        Assert.Equal(Next.NotesMarkdown, view.Parts.Notes.Markdown);
        view.Parts.GotIt.Command!.Execute(null);
        Assert.False(view.IsVisible);
        model.ShowWhatsNewIfUpdated();
        Assert.False(model.WhatsNewOpen);
    }

    [AvaloniaFact]
    public async Task A_failed_restart_tells_the_host()
    {
        var (model, service, _, host) = Make();
        await model.CheckOnStartAsync();
        service.ApplyFails = new IOException("disk full");
        await model.RestartNowCommand.ExecuteAsync();
        Assert.Equal(["prepare", "failed", "Could not install the update: disk full"], host.Log);
    }

    [AvaloniaFact]
    public async Task The_start_up_check_never_throws()
    {
        var (model, service, _, host) = Make();
        service.CheckFails = new InvalidOperationException("not installed");
        await model.CheckOnStartAsync();
        Assert.False(model.ShowBanner);
        Assert.Empty(host.Log);
    }
}
