using Velopack;
using Velopack.Locators;
using Velopack.Sources;

namespace CheeseSolutions.Updater;

/// <summary>Velopack against the app's GitHub releases: delta packages, applied by Velopack's updater process.</summary>
public sealed class VelopackUpdateService : IUpdateService
{
    private readonly UpdateManager _manager;
    private readonly UpdaterOptions _options;
    private readonly bool _overridden;

    /// <summary>
    /// <paramref name="nightlyBuilds"/> is the "Nightly builds" setting (<see cref="IUpdateState.NightlyBuilds"/>).
    /// Null follows the install: a nightly stays on <c>&lt;rid&gt;-nightly</c>, a stable install on <c>&lt;rid&gt;</c>.
    /// On: the nightly channel and GitHub prereleases. Off on a nightly install: the stable channel, which offers
    /// nothing until a stable release is newer than the installed nightly (no downgrade).
    /// </summary>
    public VelopackUpdateService(UpdaterOptions options, bool? nightlyBuilds = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options;
        var installed = InstalledChannel;
        var nightly = nightlyBuilds ?? Versions.IsNightlyChannel(installed);
        var updateOptions = new UpdateOptions
        {
            ExplicitChannel = installed is null ? null : Versions.StableChannel(installed) + (nightly ? Versions.NightlySuffix : ""),
            AllowVersionDowngrade = false,
        };
        var source = options.SourceOverride;
        _overridden = source is not null;
        // A path or URL string becomes Velopack's file or web source.
        _manager = source is null
            ? new UpdateManager(new GithubSource(options.RepositoryUrl, null, prerelease: nightly), updateOptions)
            : new UpdateManager(source, updateOptions);
    }

    /// <summary>The channel this copy was packed on; null when Velopack did not install it.</summary>
    public static string? InstalledChannel => VelopackLocator.IsCurrentSet ? VelopackLocator.Current.Channel : null;

    public UpdateMode Mode => _manager.IsInstalled ? UpdateMode.InApp : UpdateMode.None;

    public async Task<AvailableUpdate?> CheckAsync(CancellationToken ct = default)
    {
        if (!_manager.IsInstalled) return null;
        var info = await _manager.CheckForUpdatesAsync().WaitAsync(ct).ConfigureAwait(false);
        if (info is null) return null;
        var target = info.TargetFullRelease;
        var version = target.Version.ToString();
        // Velopack may offer a lateral move or downgrade after a channel switch; the suite never downgrades (the
        // "Nightly builds" setting turned off stays put until a stable release is newer).
        if (Versions.Compare(version, _options.CurrentVersion) <= 0) return null;
        return new AvailableUpdate(version, target.NotesMarkdown, _overridden ? null : _options.ReleasePage(version), info);
    }

    public Task DownloadAsync(AvailableUpdate update, Action<int> progress, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(update);
        return _manager.DownloadUpdatesAsync(Info(update), progress, ct);
    }

    public void ApplyAndRestart(AvailableUpdate update) => _manager.ApplyUpdatesAndRestart(Info(update).TargetFullRelease);

    public void ApplyOnExit(AvailableUpdate update) =>
        _manager.WaitExitThenApplyUpdates(Info(update).TargetFullRelease, silent: true, restart: false);

    private static UpdateInfo Info(AvailableUpdate update) =>
        update?.Handle as UpdateInfo ?? throw new ArgumentException("Not an update from this service.", nameof(update));
}
