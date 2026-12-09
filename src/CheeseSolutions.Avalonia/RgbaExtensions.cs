using Avalonia.Media;
using CheeseSolutions.Theme;

namespace CheeseSolutions.Avalonia;

public static class RgbaExtensions
{
    /// <summary>The Avalonia colour.</summary>
    public static Color ToColor(this Rgba c) => Color.FromArgb(c.A, c.R, c.G, c.B);

    /// <summary>The palette colour.</summary>
    public static Rgba ToRgba(this Color c) => new(c.R, c.G, c.B, c.A);
}
