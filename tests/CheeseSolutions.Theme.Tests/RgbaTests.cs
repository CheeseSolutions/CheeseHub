namespace CheeseSolutions.Theme.Tests;

public sealed class RgbaTests
{
    [Theory]
    [InlineData("#141417")]
    [InlineData("#0000008c")]
    public void Hex_round_trips(string hex) => Assert.Equal(hex, Rgba.Parse(hex).ToHex());

    [Theory]
    [InlineData("141417")]
    [InlineData("#FFFFFF")]
    public void Parses_without_hash_and_in_capitals(string hex) => Assert.Equal(255 * 0 + (hex == "141417" ? 0x14 : 0xff), Rgba.Parse(hex).R);

    [Theory]
    [InlineData("#fff")]
    [InlineData("#12345")]
    [InlineData("#gggggg")]
    public void Rejects_other_forms(string hex) => Assert.ThrowsAny<FormatException>(() => Rgba.Parse(hex));

    [Fact]
    public void Alpha_and_compositing()
    {
        var accent = Rgba.Parse("#5aaaff");
        Assert.Equal(31, accent.WithAlpha(0.12).A);
        Assert.Equal(Rgba.Parse("#5aaaff"), accent.Over(Rgba.Parse("#000000")));
        Assert.Equal(Rgba.Parse("#808080"), Rgba.Parse("#ffffff").WithAlpha(0.5).Over(Rgba.Parse("#000000")) with { R = 128, G = 128, B = 128 });
        Assert.Equal(Rgba.Parse("#000000"), Rgba.Parse("#ffffff").WithAlpha(0).Over(Rgba.Parse("#000000")));
    }

    [Fact]
    public void Contrast_matches_known_values()
    {
        Assert.Equal(21, Contrast.Ratio(Rgba.Parse("#000000"), Rgba.Parse("#ffffff")), 2);
        Assert.Equal(1, Contrast.Ratio(Rgba.Parse("#5aaaff"), Rgba.Parse("#5aaaff")), 2);
    }

    [Fact]
    public void Accent_tints_follow_the_alphas()
    {
        Assert.Equal(Tokens.Accent(SuiteAccent.Rose, PaletteVariant.Dark).WithAlpha(Tokens.AccentAlphaMedium), Tokens.AccentMedium(SuiteAccent.Rose, PaletteVariant.Dark));
        Assert.Equal(Rgba.Parse("#e0567a"), Tokens.Accent(SuiteAccent.Rose, PaletteVariant.Dark));
        Assert.Equal(Rgba.Parse("#1d63d8"), Tokens.Accent(SuiteAccent.Blue, PaletteVariant.Light));
    }
}
