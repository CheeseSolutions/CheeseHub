namespace CheeseSolutions.Updater;

/// <summary>What the updater keeps between runs; the app stores it with its own settings.</summary>
public interface IUpdateState
{
    /// <summary>Check when the app starts (settings; R19: it can be turned off).</summary>
    bool CheckForUpdates { get; set; }

    /// <summary>"Skip this version": not offered again at start, still found by a manual check.</summary>
    string? SkippedVersion { get; set; }

    /// <summary>The notes of a downloaded update, shown once as "What's new" when that version runs.</summary>
    string? PendingNotes { get; set; }

    string? PendingNotesVersion { get; set; }

    /// <summary>
    /// The "Nightly builds" setting. Null: follow the install (a nightly install stays on nightlies). Turning it off
    /// on a nightly stays put until a stable release is newer; there is no downgrade.
    /// </summary>
    bool? NightlyBuilds { get; set; }

    /// <summary>Writes the state now: an update can end the process right after.</summary>
    void Save();
}

/// <summary>
/// The update banner's logic without its UI (the same in every app): check at start, check now, download with the
/// notes kept for What's new, skip, and What's new once the new version runs. A view model wraps it and adds the
/// app's own hooks (pause the music, ask to save) before <see cref="IUpdateService.ApplyAndRestart"/>.
/// </summary>
public sealed class UpdateFlow(IUpdateService service, IUpdateState state, string currentVersion)
{
    public IUpdateService Service => service;

    public IUpdateState State => state;

    public string CurrentVersion => currentVersion;

    public bool CanCheck => service.Mode != UpdateMode.None;

    /// <summary>On start: nothing when checks are off, quiet when offline, and a skipped version stays skipped.</summary>
    public async Task<AvailableUpdate?> CheckOnStartAsync(CancellationToken ct = default)
    {
        if (service.Mode == UpdateMode.None || !state.CheckForUpdates) return null;
        try
        {
            var update = await service.CheckAsync(ct).ConfigureAwait(false);
            return update is not null && update.Version != state.SkippedVersion ? update : null;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or IOException or System.Text.Json.JsonException)
        {
            // No network, a proxy or GitHub's rate limit: not worth a message on every start.
            return null;
        }
    }

    /// <summary>"Check for updates": offers a skipped version too. Throws when the check fails, for the app to show.</summary>
    public Task<AvailableUpdate?> CheckNowAsync(CancellationToken ct = default) =>
        service.Mode == UpdateMode.None ? Task.FromResult<AvailableUpdate?>(null) : service.CheckAsync(ct);

    /// <summary>Downloads (in-app mode) and keeps the notes for What's new. Throws on failure.</summary>
    public async Task DownloadAsync(AvailableUpdate update, Action<int> progress, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(update);
        await service.DownloadAsync(update, p => progress(Math.Clamp(p, 0, 100)), ct).ConfigureAwait(false);
        state.PendingNotes = update.NotesMarkdown;
        state.PendingNotesVersion = update.Version;
        state.Save();
    }

    public void Skip(AvailableUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);
        state.SkippedVersion = update.Version;
        state.Save();
    }

    /// <summary>
    /// The first start of a new version: its notes, once. Null otherwise; stale notes (an update that never applied)
    /// are dropped, notes of an update still waiting to apply on exit are kept.
    /// </summary>
    public (string Version, string Notes)? TakeWhatsNew()
    {
        if (state.PendingNotesVersion is not { } version) return null;
        var order = Versions.Compare(version, currentVersion);
        if (order > 0) return null;
        var notes = state.PendingNotes;
        state.PendingNotes = null;
        state.PendingNotesVersion = null;
        state.Save();
        return order == 0 && !string.IsNullOrWhiteSpace(notes) ? (version, notes) : null;
    }
}
