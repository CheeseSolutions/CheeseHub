namespace CheeseSolutions.Updater;

/// <summary>How this copy of the app gets new versions (CheeseHub docs/standards/updater.md).</summary>
public enum UpdateMode
{
    /// <summary>Not installed by Velopack (a dev build, or run from the publish folder): no checks.</summary>
    None,

    /// <summary>Installed by Velopack (Setup.exe, portable zip, AppImage, macOS package): download and apply in the app.</summary>
    InApp,

    /// <summary>Distro packages, Flatpak, AUR, winget… are updated by the system: only say that a new version exists.</summary>
    NoticeOnly,
}

/// <summary>A newer release. <see cref="Handle"/> is the source's own object, passed back to download and apply.</summary>
public sealed record AvailableUpdate(string Version, string? NotesMarkdown, string? ReleaseUrl, object? Handle = null);

/// <summary>Checks for, downloads and applies updates. Tests substitute a fake.</summary>
public interface IUpdateService
{
    UpdateMode Mode { get; }

    /// <summary>How this copy is updated, when the app should say more than its default text (a package manager's command).</summary>
    string? HowToUpdate => null;

    /// <summary>Null when the app is up to date. Throws when the check fails (offline, rate limited).</summary>
    Task<AvailableUpdate?> CheckAsync(CancellationToken ct = default);

    /// <summary><see cref="UpdateMode.InApp"/> only. <paramref name="progress"/> gets 0–100, possibly from another thread.</summary>
    Task DownloadAsync(AvailableUpdate update, Action<int> progress, CancellationToken ct = default);

    /// <summary>Applies a downloaded update and restarts the app. Does not return when it works.</summary>
    void ApplyAndRestart(AvailableUpdate update);

    /// <summary>Applies a downloaded update once the app has exited, without starting it again.</summary>
    void ApplyOnExit(AvailableUpdate update);
}

/// <summary>A copy that cannot update itself: dev builds and runs from a publish folder.</summary>
public sealed class NoUpdateService : IUpdateService
{
    public UpdateMode Mode => UpdateMode.None;

    public Task<AvailableUpdate?> CheckAsync(CancellationToken ct = default) => Task.FromResult<AvailableUpdate?>(null);

    public Task DownloadAsync(AvailableUpdate update, Action<int> progress, CancellationToken ct = default) => throw new NotSupportedException();

    public void ApplyAndRestart(AvailableUpdate update) => throw new NotSupportedException();

    public void ApplyOnExit(AvailableUpdate update) => throw new NotSupportedException();
}
