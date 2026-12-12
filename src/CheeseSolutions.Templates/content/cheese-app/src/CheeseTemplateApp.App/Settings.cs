using System.Text.Json.Serialization;
//#if (avalonia)
using CheeseSolutions.Avalonia;
//#endif

namespace CheeseTemplateApp.App;

/// <summary>CheeseTemplateApp's settings, one JSON file in the config folder (CheeseHub config-paths.md).</summary>
public sealed class Settings
{
    /// <summary>The file format, for later migrations.</summary>
    public int Version { get; set; } = 1;

//#if (avalonia)
    /// <summary>One of <c>CheeseTheme.Choices</c>: System, Light, Dark, High contrast.</summary>
    public string Theme { get; set; } = "System";

    /// <summary>The main window's last size, position and state (CheeseSolutions.Avalonia).</summary>
    public WindowPlacement? Window { get; set; }

    /// <summary>An AppImage not in the applications menu said so once, on start.</summary>
    public bool DesktopEntryHinted { get; set; }
//#else
    /// <summary>Dark, Light or HighContrast (CheeseSolutions.Theme <c>PaletteVariant</c>).</summary>
    public string Theme { get; set; } = "Dark";
//#endif

    /// <summary>The updater's state (CheeseSolutions.Updater): checks on/off, skipped version, What's new, nightlies.</summary>
    public UpdateSettings Updates { get; set; } = new();
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(Settings))]
internal sealed partial class SettingsJson : JsonSerializerContext;
