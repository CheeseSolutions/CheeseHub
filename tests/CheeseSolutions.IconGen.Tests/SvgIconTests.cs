using SkiaSharp;

namespace CheeseSolutions.IconGen.Tests;

public sealed class SvgIconTests
{
    // A square in the top-left quarter (role "body") and one in the bottom-right quarter (role "rim").
    private const string Valid = """
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 100 100" width="100" height="100">
          <!-- comment -->
          <style>
            .body { fill: #fccc41; }
            /* a comment */
            .rim { fill: #e88a01 }
          </style>
          <path class="body" d="M0,0h50v50h-50z"/>
          <path class="rim" d="M50,50h50v50h-50z"/>
        </svg>
        """;

    [Fact]
    public void A_plain_icon_renders_each_path_in_its_role_colour()
    {
        using var icon = SvgIcon.Parse("icon.svg", Valid);
        var pixels = IconWriter.Render(icon, 64);

        Assert.Equal(SKColor.Parse("#fccc41"), Pixel(pixels, 64, 16, 16));
        Assert.Equal(SKColor.Parse("#e88a01"), Pixel(pixels, 64, 48, 48));
        Assert.Equal(0, Pixel(pixels, 64, 48, 16).Alpha);
    }

    [Fact]
    public void The_viewbox_origin_is_respected()
    {
        const string shifted = """
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="100 100 100 100">
              <style>.body { fill: #ff0000; }</style>
              <path class="body" d="M100,100h50v50h-50z"/>
            </svg>
            """;
        using var icon = SvgIcon.Parse("icon.svg", shifted);
        var pixels = IconWriter.Render(icon, 32);

        Assert.Equal(SKColors.Red, Pixel(pixels, 32, 8, 8));
        Assert.Equal(0, Pixel(pixels, 32, 24, 24).Alpha);
    }

    [Theory]
    [InlineData("""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 10 10"><style>.a { fill: #000; }</style><path class="a" fill="#fff" d="M0,0h1v1z"/></svg>""", "attribute 'fill'")]
    [InlineData("""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 10 10"><style>.a { fill: #000; }</style><path d="M0,0h1v1z"/></svg>""", "has no class")]
    [InlineData("""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 10 10"><style>.a { fill: #000; }</style><path class="b" d="M0,0h1v1z"/></svg>""", "class 'b'")]
    [InlineData("""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 10 10"><style>.a { fill: #000; }</style><g><path class="a" d="M0,0h1v1z"/></g></svg>""", "<g> is not allowed")]
    [InlineData("""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 10 10"><style>.a { stroke: #000; }</style><path class="a" d="M0,0h1v1z"/></svg>""", "<style> block")]
    [InlineData("""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 10 10"><style>.a { fill: #000; } .a { fill: #fff; }</style><path class="a" d="M0,0h1v1z"/></svg>""", "defined twice")]
    [InlineData("""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 10 20"><style>.a { fill: #000; }</style><path class="a" d="M0,0h1v1z"/></svg>""", "not square")]
    [InlineData("""<svg xmlns="http://www.w3.org/2000/svg" width="10" height="10"><style>.a { fill: #000; }</style><path class="a" d="M0,0h1v1z"/></svg>""", "needs a viewBox")]
    [InlineData("""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 10 10"><style>.a { fill: #000; }</style></svg>""", "no <path>")]
    [InlineData("""<svg viewBox="0 0 10 10"/>""", "SVG namespace")]
    [InlineData("""<svg""", "not well-formed")]
    public void An_icon_that_strays_from_the_standard_is_refused(string svg, string reason)
    {
        var e = Assert.Throws<IconException>(() => SvgIcon.Parse("icon.svg", svg));

        Assert.Contains(reason, e.Message, StringComparison.Ordinal);
        Assert.Equal("icon.svg", e.File);
    }

    internal static SKColor Pixel(byte[] bgra, int size, int x, int y)
    {
        var i = (y * size + x) * 4;
        return new SKColor(bgra[i + 2], bgra[i + 1], bgra[i], bgra[i + 3]);
    }
}
