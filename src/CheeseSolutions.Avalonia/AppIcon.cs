using System.Reflection;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace CheeseSolutions.Avalonia;

/// <summary>
/// The app's own icon in its UI (title bar, About, notifications): the 512 px PNG CheeseSolutions.Sdk renders from
/// <c>CheeseAppIcon</c> and embeds as <c>avares://&lt;AssemblyName&gt;/Assets/icon.png</c> (P8), so no app commits a
/// copy. XAML can name the same URI. Name the app's assembly (<c>typeof(MainWindow).Assembly</c>, or its name): without
/// one, the entry assembly is used, and in tests that is the test host.
/// </summary>
public static class AppIcon
{
    /// <summary>Where the SDK puts the icon inside the app's assembly.</summary>
    public const string Path = "/Assets/icon.png";

    public static Uri Uri(string? assembly = null) => new($"avares://{assembly ?? EntryAssembly()}{Path}");

    /// <summary>The PNG's bytes; the caller disposes the stream.</summary>
    public static Stream Open(string? assembly = null) => AssetLoader.Open(Uri(assembly));

    public static Bitmap Bitmap(string? assembly = null)
    {
        using var stream = Open(assembly);
        return new Bitmap(stream);
    }

    /// <summary>The PNG file's bytes (a launcher entry's icon, a notification's image).</summary>
    public static byte[] Png(string? assembly = null)
    {
        using var stream = Open(assembly);
        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        return bytes.ToArray();
    }

    public static Uri Uri(Assembly assembly) => Uri(Name(assembly));

    public static Stream Open(Assembly assembly) => Open(Name(assembly));

    public static Bitmap Bitmap(Assembly assembly) => Bitmap(Name(assembly));

    public static byte[] Png(Assembly assembly) => Png(Name(assembly));

    private static string Name(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        return assembly.GetName().Name ?? throw new ArgumentException("The assembly has no name.", nameof(assembly));
    }

    private static string EntryAssembly() =>
        Assembly.GetEntryAssembly()?.GetName().Name ?? throw new InvalidOperationException("No entry assembly: pass the app's assembly name.");
}
