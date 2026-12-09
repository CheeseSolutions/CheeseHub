using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace CheeseSolutions.Avalonia;

/// <summary>
/// A suite icon (ADR 0018): a geometry on a 24×24 grid (<see cref="Icons"/>, or an app's own glyph on the same grid),
/// scaled to the control's size and centred. It strokes with round caps and joins; <see cref="Filled"/> also fills.
/// Without an explicit <see cref="Stroke"/> it uses the inherited foreground, so inside a button it follows the colour
/// Fluent gives the button's presenter on hover. Its default size is 16 px.
/// </summary>
public sealed class Icon : Control
{
    /// <summary>The grid the geometries are drawn on.</summary>
    public const double GridSize = 24;

    public static readonly StyledProperty<Geometry?> DataProperty = AvaloniaProperty.Register<Icon, Geometry?>(nameof(Data));

    public static readonly StyledProperty<IBrush?> StrokeProperty = AvaloniaProperty.Register<Icon, IBrush?>(nameof(Stroke));

    /// <summary>In grid units: Lucide's 2 is 1.33 px at 16 px.</summary>
    public static readonly StyledProperty<double> StrokeThicknessProperty = AvaloniaProperty.Register<Icon, double>(nameof(StrokeThickness), 2);

    public static readonly StyledProperty<bool> FilledProperty = AvaloniaProperty.Register<Icon, bool>(nameof(Filled));

    public static readonly StyledProperty<IBrush?> ForegroundProperty = TextElement.ForegroundProperty.AddOwner<Icon>();

    static Icon()
    {
        AffectsRender<Icon>(DataProperty, StrokeProperty, StrokeThicknessProperty, FilledProperty, ForegroundProperty);
        WidthProperty.OverrideDefaultValue<Icon>(16);
        HeightProperty.OverrideDefaultValue<Icon>(16);
    }

    public Geometry? Data
    {
        get => GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    /// <summary>The colour to draw with; null (the default) uses <see cref="Foreground"/>.</summary>
    public IBrush? Stroke
    {
        get => GetValue(StrokeProperty);
        set => SetValue(StrokeProperty, value);
    }

    public double StrokeThickness
    {
        get => GetValue(StrokeThicknessProperty);
        set => SetValue(StrokeThicknessProperty, value);
    }

    /// <summary>
    /// Solid glyphs (play, pause, skip): fill the shapes and stroke them too, as Lucide's <c>fill="currentColor"</c>
    /// does, so line parts (the bar of skip-forward) stay and corners stay round.
    /// </summary>
    public bool Filled
    {
        get => GetValue(FilledProperty);
        set => SetValue(FilledProperty, value);
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        if (Data is not { } data || (Stroke ?? Foreground) is not { } brush) return;
        var size = Math.Min(Bounds.Width, Bounds.Height);
        var scale = size / GridSize;
        var dx = (Bounds.Width - size) / 2;
        var dy = (Bounds.Height - size) / 2;
        using (context.PushTransform(Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(dx, dy)))
        {
            context.DrawGeometry(Filled ? brush : null, new Pen(brush, StrokeThickness, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round), data);
        }
    }
}
