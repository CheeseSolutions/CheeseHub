using System.Globalization;

namespace CheeseSolutions.Theme;

/// <summary>An sRGB colour with alpha. Toolkit-neutral: convert it with <see cref="R"/>, <see cref="G"/>, <see cref="B"/>, <see cref="A"/>.</summary>
public readonly record struct Rgba(byte R, byte G, byte B, byte A = 255)
{
    /// <summary>Parses <c>#rrggbb</c> or <c>#rrggbbaa</c>.</summary>
    public static Rgba Parse(string hex)
    {
        ArgumentNullException.ThrowIfNull(hex);
        var s = hex.StartsWith('#') ? hex[1..] : hex;
        if (s.Length is not (6 or 8)) throw new FormatException($"Not a #rrggbb or #rrggbbaa colour: {hex}");
        byte Byte(int i) => byte.Parse(s.AsSpan(i, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return new(Byte(0), Byte(2), Byte(4), s.Length == 8 ? Byte(6) : (byte)255);
    }

    /// <summary><c>#rrggbb</c>, or <c>#rrggbbaa</c> when not opaque.</summary>
    public string ToHex() => A == 255
        ? string.Create(CultureInfo.InvariantCulture, $"#{R:x2}{G:x2}{B:x2}")
        : string.Create(CultureInfo.InvariantCulture, $"#{R:x2}{G:x2}{B:x2}{A:x2}");

    /// <summary>The same colour at <paramref name="alpha"/> (0–1), e.g. <see cref="Tokens.AccentSoft"/>.</summary>
    public Rgba WithAlpha(double alpha) => this with { A = (byte)Math.Round(Math.Clamp(alpha, 0, 1) * 255) };

    /// <summary>This colour painted over an opaque <paramref name="ground"/>: the solid colour a renderer without blending draws.</summary>
    public Rgba Over(Rgba ground)
    {
        var a = A / 255.0;
        byte Mix(byte top, byte bottom) => (byte)Math.Round(top * a + bottom * (1 - a));
        return new(Mix(R, ground.R), Mix(G, ground.G), Mix(B, ground.B));
    }

    public override string ToString() => ToHex();
}
