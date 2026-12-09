using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace CheeseSolutions.Avalonia.Updates;

/// <summary>
/// What's new after an update (ADR 0018): the title, the release notes (<see cref="MarkdownView"/>, scrolling) and
/// "Got it". Set <see cref="StyledElement.DataContext"/> to an <see cref="UpdateBannerViewModel"/>; the app decides the
/// frame (a side panel, a dialog) and shows it while <see cref="UpdateBannerViewModel.WhatsNewOpen"/> is true, which this
/// view also follows. "Got it" carries the <c>primary</c> class.
/// </summary>
public sealed class WhatsNewView : DockPanel
{
    private readonly TextBlock _title = new() { FontSize = 18, FontWeight = FontWeight.SemiBold, Margin = new Thickness(20, 14, 20, 8) };
    private readonly MarkdownView _notes = new() { Margin = new Thickness(20, 4, 20, 12) };
    private readonly Button _gotIt = new() { Content = "Got it", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(20, 8, 20, 16) };
    private UpdateBannerViewModel? _model;

    public WhatsNewView()
    {
        IsVisible = false;
        _gotIt.Classes.Add("primary");
        SetDock(_title, Dock.Top);
        SetDock(_gotIt, Dock.Bottom);
        Children.AddRange([_title, _gotIt, new ScrollViewer { HorizontalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled, Content = _notes }]);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_model is not null) _model.PropertyChanged -= OnModelChanged;
        _model = DataContext as UpdateBannerViewModel;
        if (_model is not null) _model.PropertyChanged += OnModelChanged;
        _gotIt.Command = _model?.CloseWhatsNewCommand;
        Update();
    }

    private void OnModelChanged(object? sender, PropertyChangedEventArgs e) => Update();

    private void Update()
    {
        IsVisible = _model?.WhatsNewOpen == true;
        _title.Text = _model?.WhatsNewTitle;
        _notes.Markdown = _model?.WhatsNew;
    }

    /// <summary>For tests.</summary>
    internal (TextBlock Title, MarkdownView Notes, Button GotIt) Parts => (_title, _notes, _gotIt);
}
