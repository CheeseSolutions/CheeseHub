using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia.Threading;
using CheeseSolutions.Updater;

namespace CheeseSolutions.Avalonia.Updates;

/// <summary>
/// The update banner, the Updates settings and What's new for every app (ADR 0018, from CheeseFM's view model, which came
/// from CheeseGit's). "When I quit" downloads now and installs once the app quits; "Restart now" installs at once, after
/// <see cref="IUpdateHost.PrepareRestartAsync"/>; "Skip this version"; "Remind me later". Package-manager installs get
/// a notice with the release notes link. The wording is the suite's (D26). Nothing here interrupts the user unasked.
/// </summary>
public sealed class UpdateBannerViewModel : INotifyPropertyChanged
{
    private readonly UpdaterOptions _options;
    private readonly UpdateFlow _flow;
    private readonly IUpdateHost _host;
    private readonly AsyncCommand _checkNow, _whenIQuit, _restartNow, _skip, _dismiss, _openReleasePage, _closeWhatsNew;
    private AvailableUpdate? _available;
    private bool _isDownloading, _isChecking, _readyOnExit, _whatsNewOpen;
    private int _progress;
    private string? _lastCheck, _whatsNew;

    public UpdateBannerViewModel(UpdaterOptions options, UpdateFlow flow, IUpdateHost host)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(flow);
        ArgumentNullException.ThrowIfNull(host);
        _options = options;
        _flow = flow;
        _host = host;
        _checkNow = new AsyncCommand(CheckNowAsync, () => !IsChecking && CanCheck);
        _whenIQuit = new AsyncCommand(WhenIQuitAsync, () => IsInApp && CanAct);
        _restartNow = new AsyncCommand(RestartNowAsync, () => CanRestart && CanAct);
        _skip = new AsyncCommand(Skip, () => Available is not null && CanAct);
        _dismiss = new AsyncCommand(() => Available = null, () => CanAct);
        _openReleasePage = new AsyncCommand(() => _host.OpenUrlAsync(Available?.ReleaseUrl ?? _options.ReleasesPage + "/latest"));
        _closeWhatsNew = new AsyncCommand(() => WhatsNewOpen = false);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string AppName => _options.AppName;

    public string CurrentVersion => _flow.CurrentVersion;

    public UpdateMode Mode => _flow.Service.Mode;

    public bool CanCheck => _flow.CanCheck;

    public bool IsInApp => Mode == UpdateMode.InApp;

    public bool IsNoticeOnly => Mode == UpdateMode.NoticeOnly;

    /// <summary>How this copy is updated, for the Updates settings.</summary>
    public string ModeText => _flow.Service.HowToUpdate ?? Mode switch
    {
        UpdateMode.InApp => "Updates install themselves when you quit, or right away if you choose.",
        UpdateMode.NoticeOnly => "Your package manager installs updates; you are told when there is one.",
        _ => "This copy does not update itself (a development build, or run from a folder).",
    };

    /// <summary>Check for updates when the app starts (R19: can be turned off).</summary>
    public bool CheckOnStart
    {
        get => _flow.State.CheckForUpdates;
        set
        {
            if (value == _flow.State.CheckForUpdates) return;
            _flow.State.CheckForUpdates = value;
            _flow.State.Save();
            Raise();
        }
    }

    /// <summary>Installed copies (Velopack) can follow the nightly builds; the setting takes effect at the next start.</summary>
    public bool CanChooseNightlies => IsInApp;

    /// <summary>The "Nightly builds" setting; untouched, it follows the install (a nightly stays on nightlies).</summary>
    public bool NightlyBuilds
    {
        get => _flow.State.NightlyBuilds ?? Versions.IsNightlyVersion(CurrentVersion);
        set
        {
            if (value == NightlyBuilds && _flow.State.NightlyBuilds is not null) return;
            _flow.State.NightlyBuilds = value;
            _flow.State.Save();
            Raise();
        }
    }

    /// <summary>The offered update; the banner shows while this is set.</summary>
    public AvailableUpdate? Available
    {
        get => _available;
        private set
        {
            if (Set(ref _available, value)) Raise(nameof(ShowBanner), nameof(BannerText), nameof(CanRestart));
        }
    }

    public bool ShowBanner => Available is not null;

    public bool IsDownloading
    {
        get => _isDownloading;
        private set
        {
            if (Set(ref _isDownloading, value)) Raise(nameof(BannerText), nameof(CanAct));
        }
    }

    public int Progress
    {
        get => _progress;
        private set
        {
            if (Set(ref _progress, value)) Raise(nameof(BannerText));
        }
    }

    public bool IsChecking
    {
        get => _isChecking;
        private set => Set(ref _isChecking, value);
    }

    /// <summary>Downloaded and handed to Velopack, which installs it once the app quits.</summary>
    public bool ReadyOnExit
    {
        get => _readyOnExit;
        private set
        {
            if (Set(ref _readyOnExit, value)) Raise(nameof(StatusText));
        }
    }

    /// <summary>The result of the last manual check (Updates settings).</summary>
    public string? LastCheck
    {
        get => _lastCheck;
        private set
        {
            if (Set(ref _lastCheck, value)) Raise(nameof(StatusText));
        }
    }

    public bool CanAct => !IsDownloading;

    /// <summary>"Restart now" is offered: an in-app install the host lets restart now.</summary>
    public bool CanRestart => IsInApp && _host.CanRestartNow;

    public string BannerText => Available is not { } update ? ""
        : IsDownloading ? $"Downloading {AppName} {update.Version}… {Progress}%"
        : $"{AppName} {update.Version} is available";

    public string? StatusText => ReadyOnExit ? $"The update installs when you quit {AppName}." : LastCheck;

    public AsyncCommand CheckNowCommand => _checkNow;

    /// <summary>Download now, install once the app quits (the gentle default).</summary>
    public AsyncCommand WhenIQuitCommand => _whenIQuit;

    /// <summary>Install now and restart.</summary>
    public AsyncCommand RestartNowCommand => _restartNow;

    /// <summary>Skip this version: not offered at start again, still found by a manual check.</summary>
    public AsyncCommand SkipCommand => _skip;

    /// <summary>Remind me later: the next start offers it again.</summary>
    public AsyncCommand DismissCommand => _dismiss;

    /// <summary>Package-manager installs: open the release notes.</summary>
    public AsyncCommand OpenReleasePageCommand => _openReleasePage;

    /// <summary><see cref="IUpdateHost.CanRestartNow"/> changed.</summary>
    public void RestartConditionsChanged()
    {
        Raise(nameof(CanRestart));
        _restartNow.Changed();
    }

    /// <summary>On start: silent when offline or turned off, and a skipped version stays skipped.</summary>
    public async Task CheckOnStartAsync()
    {
        AvailableUpdate? update;
        try
        {
            update = await _flow.CheckOnStartAsync().ConfigureAwait(true);
        }
        catch (Exception)
        {
            // Unasked, so unheard: any failure (Velopack's own errors too) waits for the next start or "Check now".
            return;
        }
        if (update is not null) Offer(update);
    }

    private async Task CheckNowAsync()
    {
        IsChecking = true;
        try
        {
            if (await _flow.CheckNowAsync().ConfigureAwait(true) is { } update)
            {
                Offer(update);
                LastCheck = $"{AppName} {update.Version} is available.";
            }
            else
            {
                LastCheck = $"{AppName} {CurrentVersion} is up to date.";
            }
        }
        catch (Exception e)
        {
            LastCheck = $"Could not check for updates: {e.Message}";
        }
        finally
        {
            IsChecking = false;
        }
    }

    private void Offer(AvailableUpdate update)
    {
        if (ReadyOnExit || IsDownloading) return;
        Available = update;
    }

    private async Task WhenIQuitAsync()
    {
        if (!await DownloadAsync().ConfigureAwait(true) || Available is not { } update) return;
        try
        {
            _flow.Service.ApplyOnExit(update);
            ReadyOnExit = true;
            Available = null;
            _host.Notify($"{AppName} {update.Version} installs when you quit {AppName}.");
        }
        catch (Exception e)
        {
            _host.Notify($"Could not install the update: {e.Message}");
        }
    }

    private async Task RestartNowAsync()
    {
        if (!CanRestart) return;
        if (!await DownloadAsync().ConfigureAwait(true) || Available is not { } update) return;
        if (!_host.CanRestartNow) // changed while downloading (CheeseFM: joined a vibe)
        {
            RestartConditionsChanged();
            return;
        }
        try
        {
            if (!await _host.PrepareRestartAsync().ConfigureAwait(true)) return;
        }
        catch (Exception e)
        {
            _host.Notify($"Could not prepare the restart: {e.Message}");
            return;
        }
        try
        {
            _flow.Service.ApplyAndRestart(update);
        }
        catch (Exception e)
        {
            _host.RestartFailed();
            _host.Notify($"Could not install the update: {e.Message}");
        }
    }

    private async Task<bool> DownloadAsync()
    {
        if (Available is not { } update || IsDownloading || !IsInApp) return false;
        IsDownloading = true;
        Progress = 0;
        try
        {
            // Velopack reports progress from its own threads. The flow keeps the notes for What's new.
            await _flow.DownloadAsync(update, p => Dispatcher.UIThread.Post(() => Progress = p)).ConfigureAwait(true);
            Progress = 100;
            return true;
        }
        catch (Exception e)
        {
            _host.Notify($"Could not download the update: {e.Message}");
            return false;
        }
        finally
        {
            IsDownloading = false;
        }
    }

    private void Skip()
    {
        if (Available is not { } update) return;
        _flow.Skip(update);
        Available = null;
    }

    // ------------------------------------------------------------------ What's new

    /// <summary>The installed version's notes (Markdown), shown once after an update.</summary>
    public string? WhatsNew
    {
        get => _whatsNew;
        private set => Set(ref _whatsNew, value);
    }

    /// <summary>Show the What's new view (the app decides where: a dialog, a side panel).</summary>
    public bool WhatsNewOpen
    {
        get => _whatsNewOpen;
        set => Set(ref _whatsNewOpen, value);
    }

    public string WhatsNewTitle => $"What's new in {CurrentVersion}";

    public AsyncCommand CloseWhatsNewCommand => _closeWhatsNew;

    /// <summary>The first start of a new version shows its notes once; notes of an update that never got installed are dropped.</summary>
    public void ShowWhatsNewIfUpdated()
    {
        if (_flow.TakeWhatsNew() is not var (_, notes)) return;
        WhatsNew = notes;
        WhatsNewOpen = true;
    }

    // ------------------------------------------------------------------ plumbing

    private void RefreshCommands()
    {
        foreach (var c in new[] { _checkNow, _whenIQuit, _restartNow, _skip, _dismiss }) c.Changed();
    }

    private bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        Raise(name!);
        RefreshCommands();
        return true;
    }

    private void Raise([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    private void Raise(params string[] names)
    {
        foreach (var name in names) PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
