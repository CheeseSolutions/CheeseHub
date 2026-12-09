namespace CheeseSolutions.Theme.Tests;

/// <summary>ADR 0017's contrast rules, for every variant.</summary>
public sealed class ContrastTests
{
    public static TheoryData<PaletteVariant> Variants => [PaletteVariant.Dark, PaletteVariant.Light, PaletteVariant.HighContrast];

    private static void AtLeast(double minimum, Rgba fg, Rgba bg, string what) =>
        Assert.True(Contrast.Ratio(fg, bg) >= minimum, $"{what}: {fg} on {bg} is {Contrast.Ratio(fg, bg):0.00}:1, needs {minimum}:1");

    private static IEnumerable<(string Name, Rgba Ground)> Grounds(Palette p) =>
        [("background", p.Background), ("surface", p.Surface), ("raised", p.Raised)];

    [Theory]
    [MemberData(nameof(Variants))]
    public void Text_reads_on_every_ground(PaletteVariant variant)
    {
        var p = Tokens.For(variant);
        foreach (var (name, ground) in Grounds(p))
        {
            AtLeast(Contrast.Text, p.Text, ground, $"{variant} text on {name}");
            AtLeast(Contrast.Text, p.TextMuted, ground, $"{variant} muted text on {name}");
        }
    }

    [Theory]
    [MemberData(nameof(Variants))]
    public void Accents_read_as_text_and_carry_their_foreground(PaletteVariant variant)
    {
        var p = Tokens.For(variant);
        foreach (var accent in Enum.GetValues<SuiteAccent>())
        {
            var a = Tokens.Accent(accent, variant);
            AtLeast(Contrast.Text, a, p.Background, $"{variant} {accent} on background");
            AtLeast(Contrast.Text, a, p.Surface, $"{variant} {accent} on surface");
            AtLeast(Contrast.Text, p.AccentForeground, a, $"{variant} foreground on {accent}");
        }
    }

    [Theory]
    [MemberData(nameof(Variants))]
    public void Status_colours_read_on_background_and_surface(PaletteVariant variant)
    {
        var p = Tokens.For(variant);
        foreach (var (name, c) in new[] { ("danger", p.Danger), ("warning", p.Warning), ("success", p.Success) })
        {
            AtLeast(Contrast.Text, c, p.Background, $"{variant} {name} on background");
            AtLeast(Contrast.Text, c, p.Surface, $"{variant} {name} on surface");
        }
    }

    [Theory]
    [MemberData(nameof(Variants))]
    public void Code_colours_read_where_code_sits(PaletteVariant variant)
    {
        var p = Tokens.For(variant);
        var s = p.Syntax;
        foreach (var (name, c) in new[] { ("keyword", s.Keyword), ("string", s.StringLiteral), ("number", s.Number), ("type", s.Type), ("function", s.Function), ("comment", s.Comment), ("meta", s.Meta), ("plain", s.Plain), ("punctuation", s.Punctuation) })
        {
            AtLeast(Contrast.Text, c, p.Background, $"{variant} code {name} on background");
            AtLeast(Contrast.Text, c, p.Raised, $"{variant} code {name} on raised");
        }
    }

    [Theory]
    [MemberData(nameof(Variants))]
    public void Series_colours_stand_out_as_graphics(PaletteVariant variant)
    {
        var p = Tokens.For(variant);
        Assert.Equal(8, p.Series.Count);
        for (var i = 0; i < p.Series.Count; i++) AtLeast(Contrast.Graphics, p.Series[i], p.Background, $"{variant} series {i + 1}");
    }

    [Fact]
    public void Warning_is_no_accent()
    {
        foreach (var variant in Enum.GetValues<PaletteVariant>())
        {
            foreach (var accent in Enum.GetValues<SuiteAccent>()) Assert.NotEqual(Tokens.Accent(accent, variant), Tokens.For(variant).Warning);
        }
    }
}
