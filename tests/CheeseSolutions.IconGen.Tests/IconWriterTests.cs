using System.Buffers.Binary;
using System.Text;
using SkiaSharp;

namespace CheeseSolutions.IconGen.Tests;

public sealed class IconWriterTests
{
    private const string Square = """
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 10 10">
          <style>.body { fill: #fccc41; }</style>
          <path class="body" d="M0,0h10v10h-10z"/>
        </svg>
        """;

    [Fact]
    public void The_ico_holds_every_size_with_256_as_png_and_the_rest_as_dibs()
    {
        using var icon = SvgIcon.Parse("icon.svg", Square);
        var ico = IconWriter.Write(icon, ".ico");

        Assert.Equal(0, BinaryPrimitives.ReadUInt16LittleEndian(ico));
        Assert.Equal(1, BinaryPrimitives.ReadUInt16LittleEndian(ico.AsSpan(2)));
        var count = BinaryPrimitives.ReadUInt16LittleEndian(ico.AsSpan(4));
        Assert.Equal(IconWriter.IcoSizes.Length, count);
        for (var i = 0; i < count; i++)
        {
            var entry = ico.AsSpan(6 + 16 * i, 16);
            var size = entry[0] == 0 ? 256 : entry[0];
            Assert.Equal(IconWriter.IcoSizes[i], size);
            var length = BinaryPrimitives.ReadInt32LittleEndian(entry[8..]);
            var offset = BinaryPrimitives.ReadInt32LittleEndian(entry[12..]);
            var data = ico.AsSpan(offset, length);
            if (size == 256)
            {
                using var image = SKBitmap.Decode(data.ToArray());
                Assert.Equal(256, image.Width);
            }
            else
            {
                Assert.Equal(40, BinaryPrimitives.ReadInt32LittleEndian(data));
                Assert.Equal(size, BinaryPrimitives.ReadInt32LittleEndian(data[4..]));
                Assert.Equal(size * 2, BinaryPrimitives.ReadInt32LittleEndian(data[8..]));
            }
        }
        Assert.Equal(ico.Length, 6 + 16 * count + Enumerable.Range(0, count).Sum(i => BinaryPrimitives.ReadInt32LittleEndian(ico.AsSpan(6 + 16 * i + 8))));
    }

    [Fact]
    public void The_icns_holds_every_entry_from_a_vector_source()
    {
        using var icon = SvgIcon.Parse("icon.svg", Square);
        var icns = IconWriter.Write(icon, ".icns");

        Assert.Equal("icns", Encoding.ASCII.GetString(icns, 0, 4));
        Assert.Equal(icns.Length, BinaryPrimitives.ReadInt32BigEndian(icns.AsSpan(4)));
        var types = new List<string>();
        for (var offset = 8; offset < icns.Length;)
        {
            var type = Encoding.ASCII.GetString(icns, offset, 4);
            var length = BinaryPrimitives.ReadInt32BigEndian(icns.AsSpan(offset + 4));
            using var image = SKBitmap.Decode(icns.AsSpan(offset + 8, length - 8).ToArray());
            Assert.Equal(IconWriter.IcnsEntries.Single(e => e.Type == type).Size, image.Width);
            types.Add(type);
            offset += length;
        }
        Assert.Equal(IconWriter.IcnsEntries.Select(e => e.Type), types);
    }

    [Fact]
    public void A_raster_source_is_never_upscaled()
    {
        var path = Path.Combine(Path.GetTempPath(), $"icongen-{Guid.NewGuid():N}.png");
        try
        {
            using (var bitmap = new SKBitmap(64, 64))
            {
                bitmap.Erase(SKColors.Blue);
                using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
                File.WriteAllBytes(path, data.ToArray());
            }
            using var icon = IconSource.Load(path);

            using var png = SKBitmap.Decode(IconWriter.Write(icon, ".png"));
            Assert.Equal(64, png.Width);
            var icns = IconWriter.Write(icon, ".icns");
            Assert.Equal(IconWriter.IcnsEntries.Count(e => e.Size <= 64), CountHeaders(icns));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void The_png_is_512_pixels()
    {
        using var icon = SvgIcon.Parse("icon.svg", Square);
        using var png = SKBitmap.Decode(IconWriter.Write(icon, ".png"));

        Assert.Equal(IconWriter.PngSize, png.Width);
        Assert.Equal(SKColor.Parse("#fccc41"), png.GetPixel(256, 256));
    }

    private static int CountHeaders(byte[] icns)
    {
        var count = 0;
        for (var offset = 8; offset < icns.Length; offset += BinaryPrimitives.ReadInt32BigEndian(icns.AsSpan(offset + 4)))
        {
            count++;
        }
        return count;
    }
}
