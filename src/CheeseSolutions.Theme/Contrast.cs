namespace CheeseSolutions.Theme;

/// <summary>WCAG 2 contrast. The palette meets ADR 0017's rules; use this for colours made at run time (an album tint).</summary>
public static class Contrast
{
    /// <summary>Normal text (WCAG AA).</summary>
    public const double Text = 4.5;

    /// <summary>Graphics and large text (WCAG AA).</summary>
    public const double Graphics = 3.0;

    /// <summary>Relative luminance of an opaque colour (0 black to 1 white).</summary>
    public static double Luminance(Rgba c)
    {
        static double Channel(byte v)
        {
            var s = v / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
    }

    /// <summary>The contrast ratio between two opaque colours, 1 to 21.</summary>
    public static double Ratio(Rgba a, Rgba b)
    {
        var (la, lb) = (Luminance(a), Luminance(b));
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }
}
