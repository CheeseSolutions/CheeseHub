using System.Text;

namespace CheeseSolutions.Platform;

public enum DesktopEntryStatus
{
    /// <summary>Not an AppImage: packages install their own entry, and other systems have none.</summary>
    NotApplicable,
    Missing,
    Current,

    /// <summary>The entry starts another file (the AppImage moved, or it belongs to an older app).</summary>
    Stale,

    /// <summary>The entry starts this file but an older version wrote it (other text, a former app id). Rewrite it without asking.</summary>
    Outdated,
}

/// <summary>What goes into an app's launcher entry.</summary>
/// <param name="AppId">The Linux app id (<c>io.github.CheeseSolutions.CheeseGit</c>): icon name and WM_CLASS.</param>
/// <param name="FileName">The <c>.desktop</c> file name; keep an older app's name so its entry is replaced, not doubled.</param>
/// <param name="Name">The name in the launcher.</param>
/// <param name="GenericName">What the app is (<c>Git client</c>).</param>
/// <param name="Comment">One line about it.</param>
/// <param name="Categories">freedesktop categories, each ending in <c>;</c>.</param>
/// <param name="Keywords">Search words, each ending in <c>;</c>.</param>
public sealed record DesktopEntryInfo(string AppId, string FileName, string Name, string GenericName, string Comment, string Categories, string Keywords)
{
    /// <summary>Earlier app ids: their icon files, and entries named <c>&lt;id&gt;.desktop</c>, are deleted when the entry is written.</summary>
    public IReadOnlyList<string> FormerAppIds { get; init; } = [];

    /// <summary>What follows the program on the <c>Exec=</c> line: a field code (<c>%F</c>: the files opened with the app), or empty.</summary>
    public string ExecArguments { get; init; } = "%F";

    /// <summary>Extra lines (<c>MimeType=…</c>), each a full <c>Key=Value</c>.</summary>
    public IReadOnlyList<string> ExtraLines { get; init; } = [];
}

/// <summary>
/// Puts an AppImage into the application launcher: a <c>.desktop</c> file and the icon under <c>$XDG_DATA_HOME</c>.
/// AppImages have no installer, so without this the app only starts from a file manager.
/// </summary>
public static class DesktopEntry
{
    /// <summary>Velopack's (and every) AppImage runtime sets <c>APPIMAGE</c> to the image file's path.</summary>
    public static string? AppImagePath =>
        OperatingSystem.IsLinux() && Environment.GetEnvironmentVariable("APPIMAGE") is { Length: > 0 } path ? path : null;

    public static string DataHome =>
        Environment.GetEnvironmentVariable("XDG_DATA_HOME") is { Length: > 0 } dir && Path.IsPathRooted(dir)
            ? dir
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share");

    public static string DesktopFilePath(DesktopEntryInfo info, string dataHome) => Path.Combine(dataHome, "applications", info.FileName);

    private static string IconDirectory(string dataHome) => Path.Combine(dataHome, "icons", "hicolor", "512x512", "apps");

    private static string IconPath(DesktopEntryInfo info, string dataHome) => Path.Combine(IconDirectory(dataHome), info.AppId + ".png");

    public static DesktopEntryStatus Check(DesktopEntryInfo info, string? appImage, string dataHome)
    {
        ArgumentNullException.ThrowIfNull(info);
        if (appImage is null) return DesktopEntryStatus.NotApplicable;
        string text;
        try
        {
            text = File.ReadAllText(DesktopFilePath(info, dataHome));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return DesktopEntryStatus.Missing;
        }
        var exec = text.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.StartsWith("Exec=", StringComparison.Ordinal));
        if (exec != "Exec=" + ExecLine(appImage, info.ExecArguments)) return DesktopEntryStatus.Stale;
        return text == Contents(info, ExecLine(appImage, info.ExecArguments), IconPath(info, dataHome)) ? DesktopEntryStatus.Current : DesktopEntryStatus.Outdated;
    }

    /// <summary>Writes the icon and the entry. Throws on I/O errors; the caller reports them.</summary>
    public static void Register(DesktopEntryInfo info, string appImage, string dataHome, byte[] iconPng)
    {
        ArgumentNullException.ThrowIfNull(info);
        Directory.CreateDirectory(IconDirectory(dataHome));
        var icon = IconPath(info, dataHome);
        File.WriteAllBytes(icon, iconPng);
        var file = DesktopFilePath(info, dataHome);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var temp = file + ".tmp";
        File.WriteAllText(temp, Contents(info, ExecLine(appImage, info.ExecArguments), icon));
        File.Move(temp, file, overwrite: true);

        // What an earlier app id left behind: its icon, and its entry when the file had another name.
        foreach (var former in info.FormerAppIds)
        {
            File.Delete(Path.Combine(IconDirectory(dataHome), former + ".png"));
            if (former + ".desktop" != info.FileName) File.Delete(Path.Combine(dataHome, "applications", former + ".desktop"));
        }
    }

    internal static string Contents(DesktopEntryInfo info, string exec, string icon)
    {
        var text = new StringBuilder();
        text.Append("[Desktop Entry]\n")
            .Append("Type=Application\n")
            .Append("Name=").Append(info.Name).Append('\n')
            .Append("GenericName=").Append(info.GenericName).Append('\n')
            .Append("Comment=").Append(info.Comment).Append('\n')
            .Append("Exec=").Append(exec).Append('\n')
            .Append("Icon=").Append(icon).Append('\n')
            .Append("Terminal=false\n")
            .Append("Categories=").Append(info.Categories).Append('\n')
            .Append("Keywords=").Append(info.Keywords).Append('\n')
            .Append("StartupWMClass=").Append(info.AppId).Append('\n');
        foreach (var line in info.ExtraLines) text.Append(line).Append('\n');
        return text.ToString();
    }

    /// <summary>The program quoted by the Desktop Entry rules (spaces, quotes, $ and backticks), then <paramref name="arguments"/>.</summary>
    internal static string ExecLine(string program, string arguments = "%F")
    {
        var needsQuotes = program.Any(c => c is ' ' or '\t' or '"' or '\'' or '\\' or '>' or '<' or '~' or '|' or '&' or ';' or '$' or '*' or '?' or '#' or '(' or ')' or '`');
        var escaped = new StringBuilder();
        foreach (var c in program)
        {
            if (needsQuotes && c is '"' or '`' or '$' or '\\') escaped.Append('\\');
            // A literal % must be doubled, in or out of quotes (field codes).
            escaped.Append(c == '%' ? "%%" : c.ToString());
        }
        // Inside a desktop file's string value, a backslash is itself escaped once more.
        var value = needsQuotes ? "\"" + escaped.ToString().Replace("\\", "\\\\", StringComparison.Ordinal) + "\"" : escaped.ToString();
        return arguments.Length == 0 ? value : value + " " + arguments;
    }
}
