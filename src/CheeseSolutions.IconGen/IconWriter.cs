using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text;
using SkiaSharp;

namespace CheeseSolutions.IconGen;

/// <summary>Encodes an icon source as .ico, .icns or a 512 px .png.</summary>
internal static class IconWriter
{
    /// <summary>The sizes Explorer, the taskbar and Start ask for at 100–250% scaling.</summary>
    public static readonly int[] IcoSizes = [16, 20, 24, 32, 40, 48, 64, 256];

    /// <summary>The .icns entries: OSType and pixel size. The @2x types (ic11–ic14) hold twice their point size.</summary>
    public static readonly (string Type, int Size)[] IcnsEntries =
        [("icp4", 16), ("ic11", 32), ("icp5", 32), ("ic12", 64), ("icp6", 64), ("ic07", 128), ("ic13", 256), ("ic08", 256), ("ic14", 512), ("ic09", 512)];

    public const int PngSize = 512;

    public static byte[] Write(IIconSource source, string extension) => extension.ToUpperInvariant() switch
    {
        ".ICO" => WriteIco(source),
        ".ICNS" => WriteIcns(source),
        ".PNG" => EncodePng(source, Math.Min(PngSize, source.MaxSize)),
        var other => throw new ArgumentException($"unknown icon format: {other}", nameof(extension)),
    };

    // Sizes below 256 are 32-bit DIBs, 256 is PNG: the layout Windows' own icons use, which every consumer (the
    // compiler's Win32 resources, Velopack's Setup.exe, Explorer) reads.
    private static byte[] WriteIco(IIconSource source)
    {
        var images = IcoSizes.Select(s => (Size: s, Data: s == 256 ? EncodePng(source, s) : EncodeDib(source, s))).ToList();

        using var output = new MemoryStream();
        using (var w = new BinaryWriter(output, Encoding.UTF8, leaveOpen: true))
        {
            w.Write((ushort)0); // reserved
            w.Write((ushort)1); // type: icon
            w.Write((ushort)images.Count);
            var offset = 6 + 16 * images.Count;
            foreach (var (size, data) in images)
            {
                w.Write((byte)(size >= 256 ? 0 : size)); // 0 means 256
                w.Write((byte)(size >= 256 ? 0 : size));
                w.Write((byte)0); // palette size
                w.Write((byte)0); // reserved
                w.Write((ushort)1); // planes
                w.Write((ushort)32); // bits per pixel
                w.Write(data.Length);
                w.Write(offset);
                offset += data.Length;
            }
            foreach (var (_, data) in images)
            {
                w.Write(data);
            }
        }
        return output.ToArray();
    }

    // PNG entries for 16–512 px and their @2x variants, up to the source's size (no upscaling).
    private static byte[] WriteIcns(IIconSource source)
    {
        var chunks = IcnsEntries.Where(e => e.Size <= source.MaxSize).Select(e => (e.Type, Data: EncodePng(source, e.Size))).ToList();
        using var output = new MemoryStream();
        Span<byte> length = stackalloc byte[4];
        output.Write("icns"u8);
        BinaryPrimitives.WriteInt32BigEndian(length, 8 + chunks.Sum(c => 8 + c.Data.Length));
        output.Write(length);
        foreach (var (type, data) in chunks)
        {
            output.Write(Encoding.ASCII.GetBytes(type));
            BinaryPrimitives.WriteInt32BigEndian(length, 8 + data.Length);
            output.Write(length);
            output.Write(data);
        }
        return output.ToArray();
    }

    /// <summary>Straight-alpha BGRA, top-down.</summary>
    internal static byte[] Render(IIconSource source, int size)
    {
        using var surface = SKSurface.Create(new SKImageInfo(size, size, SKColorType.Bgra8888, SKAlphaType.Premul));
        surface.Canvas.Clear(SKColors.Transparent);
        source.Draw(surface.Canvas, size);
        var pixels = new byte[size * size * 4];
        var info = new SKImageInfo(size, size, SKColorType.Bgra8888, SKAlphaType.Unpremul);
        var handle = GCHandle.Alloc(pixels, GCHandleType.Pinned);
        try
        {
            if (!surface.ReadPixels(info, handle.AddrOfPinnedObject(), size * 4, 0, 0))
            {
                throw new InvalidOperationException("ReadPixels failed");
            }
        }
        finally
        {
            handle.Free();
        }
        return pixels;
    }

    private static byte[] EncodePng(IIconSource source, int size)
    {
        var pixels = Render(source, size);
        using var bitmap = new SKBitmap(new SKImageInfo(size, size, SKColorType.Bgra8888, SKAlphaType.Unpremul));
        Marshal.Copy(pixels, 0, bitmap.GetPixels(), pixels.Length);
        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private static byte[] EncodeDib(IIconSource source, int size)
    {
        var pixels = Render(source, size);
        var maskStride = (size + 31) / 32 * 4;
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms);
        // BITMAPINFOHEADER. The height covers the colour bitmap and the AND mask, hence twice the size.
        w.Write(40);
        w.Write(size);
        w.Write(size * 2);
        w.Write((ushort)1);
        w.Write((ushort)32);
        w.Write(0); // BI_RGB
        w.Write(size * size * 4 + maskStride * size);
        w.Write(0);
        w.Write(0);
        w.Write(0);
        w.Write(0);
        for (var y = size - 1; y >= 0; y--)
        {
            w.Write(pixels, y * size * 4, size * 4); // bottom-up
        }
        // The AND mask is ignored for 32-bit images (alpha wins), but it must be there.
        w.Write(new byte[maskStride * size]);
        w.Flush();
        return ms.ToArray();
    }
}
