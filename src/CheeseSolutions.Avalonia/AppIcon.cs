using System.Reflection;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace CheeseSolutions.Avalonia;

/// <summary>
/// The app's own icon in its UI (title bar, About, notifications): the 512 px PNG CheeseSolutions.Sdk renders from
/// <c>CheeseAppIcon</c> and embeds as <c>avares://&lt;AssemblyName&gt;/Assets/icon.png</c> (P8), so no app commits a
/// copy. XAML can name the same URI. <c>assembly</c> is the app's executable's assembly name; null: the entry assembly
/// (pass it in tests, where the entry assembly is the test host).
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

    private static string EntryAssembly() =>
        Assembly.GetEntryAssembly()?.GetName().Name ?? throw new InvalidOperationException("No entry assembly: pass the app's assembly name.");
}
