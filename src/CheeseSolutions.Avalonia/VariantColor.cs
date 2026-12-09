using CheeseSolutions.Theme;

namespace CheeseSolutions.Avalonia;

/// <summary>An app colour with a value per variant (an app token, ADR 0017: CheeseCAD's axes, CheeseFM's covers).</summary>
public readonly record struct VariantColor(Rgba Dark, Rgba Light, Rgba HighContrast)
{
    /// <summary>The same value in every variant.</summary>
    public VariantColor(Rgba all)
        : this(all, all, all)
    {
    }

    public Rgba For(PaletteVariant variant) => variant switch
    {
        PaletteVariant.Light => Light,
        PaletteVariant.HighContrast => HighContrast,
        _ => Dark,
    };
}
