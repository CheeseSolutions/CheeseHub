using System.ComponentModel;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using CheeseSolutions.Avalonia.Updates;
using CheeseSolutions.Platform;

namespace CheeseSolutions.Avalonia;

/// <summary>
/// "Add to applications menu" for an AppImage (P8, from CheeseGit's and CheeseFM's copies): AppImages have no installer,
/// so the app offers the launcher entry itself (CheeseSolutions.Platform <see cref="DesktopEntry"/>). Packages and other
/// systems never see it. The app decides where the offer appears (a menu item, a settings section) and whether to ask
/// on start; <see cref="Check"/> says when there is something to offer.
/// </summary>
public sealed class DesktopEntryViewModel : INotifyPropertyChanged
{
    private readonly DesktopEntryInfo _info;
    private readonly Func<byte[]> _iconPng;
    private readonly Action<string> _notify, _error;
    private readonly AsyncCommand _register;
    private DesktopEntryStatus _status = DesktopEntryStatus.NotApplicable;

    /// <param name="info">What goes into the entry.</param>
    /// <param name="app">The app's assembly, whose embedded icon (<see cref="AppIcon"/>) the entry uses.</param>
    /// <param name="notify">A short message for the app's notice area.</param>
    /// <param name="error">A failure message; default: <paramref name="notify"/>.</param>
    public DesktopEntryViewModel(DesktopEntryInfo info, Assembly app, Action<string> notify, Action<string>? error = null)
        : this(info, () => AppIcon.Png(app), notify, error)
    {
        ArgumentNullException.ThrowIfNull(app);
    }

    /// <param name="appAssembly">The app's assembly name, for code that cannot name its type (a library shared with Android).</param>
    public DesktopEntryViewModel(DesktopEntryInfo info, string appAssembly, Action<string> notify, Action<string>? error = null)
        : this(info, () => AppIcon.Png(appAssembly), notify, error)
    {
        ArgumentException.ThrowIfNullOrEmpty(appAssembly);
    }

    internal DesktopEntryViewModel(DesktopEntryInfo info, Func<byte[]> iconPng, Action<string> notify, Action<string>? error = null)
    {
        ArgumentNullException.ThrowIfNull(info);
        ArgumentNullException.ThrowIfNull(notify);
        _info = info;
        _iconPng = iconPng;
        _notify = notify;
        _error = error ?? notify;
        _register = new AsyncCommand(() => { Register(); }, () => CanRegister);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The running AppImage, or null (packages, other systems). Tests set it.</summary>
    public string? AppImagePath { get; init; } = DesktopEntry.AppImagePath;

    /// <summary><c>$XDG_DATA_HOME</c>. Tests set it.</summary>
    public string DataHome { get; init; } = DesktopEntry.DataHome;

    /// <summary>The launcher's entry as of the last <see cref="Check"/> or <see cref="Register"/>.</summary>
    public DesktopEntryStatus Status
    {
        get => _status;
        private set
        {
            if (_status == value) return;
            _status = value;
            Changed();
            Changed(nameof(CanRegister));
            Changed(nameof(Prompt));
            Changed(nameof(ActionText));
            _register.Changed();
        }
    }

    /// <summary>The launcher lacks this AppImage, or starts another file: show the offer.</summary>
    public bool CanRegister => Status is DesktopEntryStatus.Missing or DesktopEntryStatus.Stale or DesktopEntryStatus.Outdated;

    /// <summary>The offer, as a question (an info bar, a settings line).</summary>
    public string Prompt => Status == DesktopEntryStatus.Stale
        ? $"The applications menu starts {_info.Name} from another file. Point it to this one?"
        : $"Add {_info.Name} to your applications menu?";

    /// <summary>The offer's button: <c>Add</c>, or <c>Update</c> for an entry that starts another file.</summary>
    public string ActionText => Status == DesktopEntryStatus.Stale ? "Update" : "Add";

    public ICommand RegisterCommand => _register;

    /// <summary>
    /// Looks at the launcher (on start). An entry an older version wrote for this same file is brought up to date without
    /// asking, or the launcher no longer matches the windows to it. True when there is something to offer
    /// (<see cref="CanRegister"/>); asking on start, and only once, is the app's choice.
    /// </summary>
    public bool Check()
    {
        Status = DesktopEntry.Check(_info, AppImagePath, DataHome);
        if (Status == DesktopEntryStatus.Outdated && AppImagePath is { } appImage)
        {
            try
            {
                DesktopEntry.Register(_info, appImage, DataHome, _iconPng());
                Status = DesktopEntry.Check(_info, appImage, DataHome);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // It still starts this file; the offer stays and the next start tries again.
            }
        }
        return CanRegister;
    }

    /// <summary>Writes the entry and says how it went. False when it failed or there is no AppImage.</summary>
    public bool Register()
    {
        if (AppImagePath is not { } appImage) return false;
        try
        {
            DesktopEntry.Register(_info, appImage, DataHome, _iconPng());
            Status = DesktopEntry.Check(_info, appImage, DataHome);
            _notify($"{_info.Name} is in your applications menu.");
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _error($"Could not add {_info.Name} to the applications menu: {e.Message}");
            return false;
        }
    }

    private void Changed([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
