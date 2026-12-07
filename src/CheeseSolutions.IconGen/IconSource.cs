using SkiaSharp;

namespace CheeseSolutions.IconGen;

/// <summary>A master icon that can be drawn at any pixel size: a plain SVG or, for older apps, a PNG.</summary>
internal interface IIconSource : IDisposable
{
    /// <summary>The largest size worth rendering: a raster is never upscaled.</summary>
    int MaxSize { get; }

    /// <summary>Draws the icon to fill a <paramref name="size"/> × <paramref name="size"/> canvas.</summary>
    void Draw(SKCanvas canvas, int size);
}

internal static class IconSource
{
    public static IIconSource Load(string path) => Path.GetExtension(path).ToUpperInvariant() switch
    {
        ".SVG" => SvgIcon.Parse(path, File.ReadAllText(path)),
        ".PNG" => RasterIcon.Load(path),
        var other => throw new IconException(path, $"unknown icon source format '{other}' (use .svg or .png)"),
    };
}

internal sealed class RasterIcon(SKImage image) : IIconSource
{
    public int MaxSize => Math.Min(image.Width, image.Height);

    public static RasterIcon Load(string path) =>
        new(SKImage.FromEncodedData(path) ?? throw new IconException(path, "not a readable image"));

    // Mipmapped sampling: a plain bilinear 512→16 skips most source pixels and aliases.
    public void Draw(SKCanvas canvas, int size) =>
        canvas.DrawImage(image, new SKRect(0, 0, size, size), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));

    public void Dispose() => image.Dispose();
}
