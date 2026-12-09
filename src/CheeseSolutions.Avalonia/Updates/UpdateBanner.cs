using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace CheeseSolutions.Avalonia.Updates;

/// <summary>
/// The update bar (ADR 0018): icon, "&lt;App&gt; 1.2.3 is available" (or the download progress), "When I quit",
/// "Restart now", "Release notes" for package-manager installs, "Skip" and ×. Set <see cref="StyledElement.DataContext"/>
/// to an <see cref="UpdateBannerViewModel"/>; the bar shows only while an update is offered. Main actions carry the
/// <c>primary</c> class and the rest <c>flat</c>, so the app's own button styles apply.
/// </summary>
public sealed class UpdateBanner : Border
{
    private readonly TextBlock _text = new() { VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly Button _whenIQuit, _restartNow, _releaseNotes, _skip, _dismiss;
    private UpdateBannerViewModel? _model;

    public UpdateBanner()
    {
        this[!BackgroundProperty] = this.GetResourceObservable(ThemeKeys.Raised).ToBinding();
        this[!BorderBrushProperty] = this.GetResourceObservable(ThemeKeys.Border).ToBinding();
        BorderThickness = new Thickness(0, 1, 0, 0);
        Padding = new Thickness(16, 7);
        IsVisible = false;

        var icon = new Icon { Data = Icons.Download, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
        icon[!Icon.StrokeProperty] = icon.GetResourceObservable(ThemeKeys.Accent).ToBinding();
        _whenIQuit = Action("When I quit", "primary");
        _restartNow = Action("Restart now", "flat");
        _releaseNotes = Action("Release notes", "primary");
        _skip = Action("Skip", "flat");
        ToolTip.SetTip(_skip, "Skip this version");
        _dismiss = Action(new Icon { Data = Icons.X, Width = 14, Height = 14 }, "flat");
        ToolTip.SetTip(_dismiss, "Remind me next time");

        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(10, 0, 0, 0) };
        actions.Children.AddRange([_whenIQuit, _restartNow, _releaseNotes, _skip, _dismiss]);
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        Grid.SetColumn(_text, 1);
        Grid.SetColumn(actions, 2);
        row.Children.AddRange([icon, _text, actions]);
        Child = row;
    }

    /// <summary>Tooltip of "Restart now"; CheeseFM adds that the music picks up where it was.</summary>
    public string? RestartNowTip { get; set; }

    private static Button Action(object content, string cssClass)
    {
        var button = new Button { Content = content, VerticalAlignment = VerticalAlignment.Center };
        button.Classes.Add(cssClass);
        return button;
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_model is not null) _model.PropertyChanged -= OnModelChanged;
        _model = DataContext as UpdateBannerViewModel;
        if (_model is not null) _model.PropertyChanged += OnModelChanged;
        _whenIQuit.Command = _model?.WhenIQuitCommand;
        _restartNow.Command = _model?.RestartNowCommand;
        _releaseNotes.Command = _model?.OpenReleasePageCommand;
        _skip.Command = _model?.SkipCommand;
        _dismiss.Command = _model?.DismissCommand;
        Update();
    }

    private void OnModelChanged(object? sender, PropertyChangedEventArgs e) => Update();

    private void Update()
    {
        if (_model is not { } m)
        {
            IsVisible = false;
            return;
        }
        IsVisible = m.ShowBanner;
        _text.Text = m.BannerText;
        _whenIQuit.IsVisible = m.IsInApp;
        _restartNow.IsVisible = m.CanRestart;
        _releaseNotes.IsVisible = m.IsNoticeOnly;
        ToolTip.SetTip(_whenIQuit, $"Download it now and install it when you quit {m.AppName}");
        ToolTip.SetTip(_restartNow, RestartNowTip ?? $"Install it now and restart {m.AppName}");
        ToolTip.SetTip(_releaseNotes, "Open the release page; your package manager installs the update");
    }

    /// <summary>For tests.</summary>
    internal (TextBlock Text, Button WhenIQuit, Button RestartNow, Button ReleaseNotes, Button Skip, Button Dismiss) Parts =>
        (_text, _whenIQuit, _restartNow, _releaseNotes, _skip, _dismiss);
}
