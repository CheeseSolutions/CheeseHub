using System.Text.Json.Serialization;

namespace CheeseTemplateApp.App;

/// <summary>CheeseTemplateApp's settings, one JSON file in the config folder (CheeseHub config-paths.md).</summary>
public sealed class Settings
{
    /// <summary>The file format, for later migrations.</summary>
    public int Version { get; set; } = 1;

    /// <summary>Dark, Light or HighContrast (CheeseSolutions.Theme <c>PaletteVariant</c>).</summary>
    public string Theme { get; set; } = "Dark";

    // The updater's state (IUpdateState): see SettingsUpdateState.
    public bool CheckForUpdates { get; set; } = true;

    public string? SkippedVersion { get; set; }

    public string? PendingNotes { get; set; }

    public string? PendingNotesVersion { get; set; }

    /// <summary>The "Nightly builds" setting; null follows the install.</summary>
    public bool? NightlyBuilds { get; set; }
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(Settings))]
internal sealed partial class SettingsJson : JsonSerializerContext;

/// <summary>The updater's state in <see cref="Settings"/>.</summary>
internal sealed class SettingsUpdateState(JsonSettingsStore<Settings> store) : IUpdateState
{
    private Settings Settings => store.Settings;

    public bool CheckForUpdates
    {
        get => Settings.CheckForUpdates;
        set => Settings.CheckForUpdates = value;
    }

    public string? SkippedVersion
    {
        get => Settings.SkippedVersion;
        set => Settings.SkippedVersion = value;
    }

    public string? PendingNotes
    {
        get => Settings.PendingNotes;
        set => Settings.PendingNotes = value;
    }

    public string? PendingNotesVersion
    {
        get => Settings.PendingNotesVersion;
        set => Settings.PendingNotesVersion = value;
    }

    public bool? NightlyBuilds
    {
        get => Settings.NightlyBuilds;
        set => Settings.NightlyBuilds = value;
    }

    public void Save() => store.Save();
}
