using System.ComponentModel;
using System.Runtime.CompilerServices;
using CheeseSolutions.Avalonia;
using CheeseSolutions.Avalonia.Updates;

namespace CheeseTemplateApp.App;

/// <summary>The main window's state: the settings panel, the update banner and the app's notices.</summary>
internal sealed class MainViewModel : INotifyPropertyChanged, IUpdateHost
{
    private readonly AppMain _app;
    private readonly CheeseTheme _theme;
    private bool _settingsOpen;
    private string? _status;

    public MainViewModel(AppMain app, CheeseTheme theme)
    {
        _app = app;
        _theme = theme;
        Updates = new UpdateBannerViewModel(AppMain.UpdaterOptions, app.Updates, this);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Title { get; } = CheeseApp.Name;

    public string Greeting { get; } = Core.Greeting.For("");

    public string VersionText { get; } = $"{CheeseApp.Name} {CheeseApp.Version}";

    /// <summary>The update banner, What's new and the update settings (CheeseSolutions.Avalonia).</summary>
    public UpdateBannerViewModel Updates { get; }

    public IReadOnlyList<string> ThemeChoices { get; } = CheeseTheme.Choices;

    public string SelectedTheme
    {
        get => _theme.Choice;
        set
        {
            if (value == _theme.Choice) return;
            _theme.Select(value);
            _app.Settings.Settings.Theme = _theme.Choice;
            _app.Settings.Save();
            Raise();
        }
    }

    public bool SettingsOpen
    {
        get => _settingsOpen;
        set => Set(ref _settingsOpen, value);
    }

    /// <summary>A short notice in the status bar (the updater's messages).</summary>
    public string? Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    /// <summary>Opens a web page; the window sets it (its launcher).</summary>
    public Func<string, Task>? OpenUrl { get; set; }

    public void Notify(string message) => Status = message;

    public Task OpenUrlAsync(string url) => OpenUrl?.Invoke(url) ?? Task.CompletedTask;

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        Raise(name);
    }

    private void Raise([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
