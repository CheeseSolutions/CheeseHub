namespace CheeseSolutions.Avalonia.Updates;

/// <summary>What the update banner needs from the app (ADR 0018). Storage is <see cref="CheeseSolutions.Updater.IUpdateState"/>.</summary>
public interface IUpdateHost
{
    /// <summary>
    /// "Restart now" is offered (default: yes). CheeseFM says no while a vibe runs, which a restart would end; only
    /// "When I quit" stays. Call <see cref="UpdateBannerViewModel.RestartConditionsChanged"/> when it changes.
    /// </summary>
    bool CanRestartNow => true;

    /// <summary>
    /// Runs right before the update restarts the app, after the download: pause the music and save the queue
    /// (CheeseFM), ask to save the document (CheeseCAD). False cancels the restart; the update stays downloaded and
    /// "When I quit" still works. Complete only once everything is on disk: the process ends right after.
    /// </summary>
    Task<bool> PrepareRestartAsync() => Task.FromResult(true);

    /// <summary>
    /// The update could not be applied after <see cref="PrepareRestartAsync"/> said yes: undo what it set up for the
    /// next start (CheeseFM: the flag that resumes playback). The user is told through <see cref="Notify"/>.
    /// </summary>
    void RestartFailed()
    {
    }

    /// <summary>A short message for the app's notice area (status bar, toast).</summary>
    void Notify(string message);

    /// <summary>Opens a web page (release notes for package-manager installs).</summary>
    Task OpenUrlAsync(string url);
}
