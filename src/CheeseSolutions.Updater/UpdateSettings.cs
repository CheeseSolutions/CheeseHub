using System.Text.Json;
using System.Text.Json.Nodes;

namespace CheeseSolutions.Updater;

/// <summary>
/// The updater's state as part of an app's JSON settings (P8): a property <c>public UpdateSettings Updates { get; set; } = new();</c>
/// in the settings class, and <see cref="Bind"/> gives <see cref="UpdateFlow"/> its <see cref="IUpdateState"/>. Add
/// the type to nothing else: the app's <c>JsonSerializerContext</c> picks it up through the property.
/// </summary>
public sealed class UpdateSettings
{
    /// <summary>The property names, as C# writes them (a naming policy converts them).</summary>
    internal static readonly string[] Names = [nameof(CheckForUpdates), nameof(SkippedVersion), nameof(PendingNotes), nameof(PendingNotesVersion), nameof(NightlyBuilds)];

    /// <inheritdoc cref="IUpdateState.CheckForUpdates"/>
    public bool CheckForUpdates { get; set; } = true;

    /// <inheritdoc cref="IUpdateState.SkippedVersion"/>
    public string? SkippedVersion { get; set; }

    /// <inheritdoc cref="IUpdateState.PendingNotes"/>
    public string? PendingNotes { get; set; }

    public string? PendingNotesVersion { get; set; }

    /// <inheritdoc cref="IUpdateState.NightlyBuilds"/>
    public bool? NightlyBuilds { get; set; }

    /// <summary>This object as the updater's state; <paramref name="save"/> writes the app's settings file.</summary>
    public IUpdateState Bind(Action save)
    {
        ArgumentNullException.ThrowIfNull(save);
        return new Bound(this, save);
    }

    /// <summary>
    /// Moves the updater's fields from the top level of a settings file (how the apps kept them before) into the
    /// object <paramref name="key"/>, for <c>JsonSettingsStore.Load</c>'s <c>migrate</c>. <paramref name="naming"/> is
    /// the settings' naming policy (null: the C# names); <paramref name="oldNames"/> maps a property name to the
    /// app's own earlier name (CheeseGit: <c>PendingNotes</c> → <c>PendingChangelog</c>). Does nothing when
    /// <paramref name="key"/> already exists. Returns whether anything moved.
    /// </summary>
    public static bool MoveFromTopLevel(JsonObject settings, string key, JsonNamingPolicy? naming = null, IReadOnlyDictionary<string, string>? oldNames = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentException.ThrowIfNullOrEmpty(key);
        if (settings.ContainsKey(key))
        {
            return false;
        }
        var updates = new JsonObject();
        foreach (var name in Names)
        {
            var old = Convert(oldNames is not null && oldNames.TryGetValue(name, out var o) ? o : name, naming);
            if (settings.Remove(old, out var value))
            {
                updates[Convert(name, naming)] = value;
            }
        }
        if (updates.Count == 0)
        {
            return false;
        }
        settings[key] = updates;
        return true;
    }

    private static string Convert(string name, JsonNamingPolicy? naming) => naming?.ConvertName(name) ?? name;

    private sealed class Bound(UpdateSettings settings, Action save) : IUpdateState
    {
        public bool CheckForUpdates { get => settings.CheckForUpdates; set => settings.CheckForUpdates = value; }

        public string? SkippedVersion { get => settings.SkippedVersion; set => settings.SkippedVersion = value; }

        public string? PendingNotes { get => settings.PendingNotes; set => settings.PendingNotes = value; }

        public string? PendingNotesVersion { get => settings.PendingNotesVersion; set => settings.PendingNotesVersion = value; }

        public bool? NightlyBuilds { get => settings.NightlyBuilds; set => settings.NightlyBuilds = value; }

        public void Save() => save();
    }
}

/// <summary>
/// The updater's state in a key-value store (an app that keeps its settings in a database, like CheeseFM): the keys
/// <c>update.check</c> ("0" off), <c>update.skipped</c>, <c>update.notes</c>, <c>update.notesVersion</c> and
/// <c>update.nightly</c> ("1", "0", "" follow the install). An empty value is no value.
/// </summary>
/// <param name="get">Reads a key; null when it is not set.</param>
/// <param name="set">Writes a key.</param>
/// <param name="save">Writes now, when <paramref name="set"/> does not (null: nothing to do).</param>
public sealed class KeyValueUpdateState(Func<string, string?> get, Action<string, string> set, Action? save = null) : IUpdateState
{
    public const string CheckKey = "update.check";
    public const string SkippedKey = "update.skipped";
    public const string NotesKey = "update.notes";
    public const string NotesVersionKey = "update.notesVersion";
    public const string NightlyKey = "update.nightly";

    public bool CheckForUpdates
    {
        get => get(CheckKey) != "0";
        set => set(CheckKey, value ? "1" : "0");
    }

    public string? SkippedVersion
    {
        get => Value(SkippedKey);
        set => set(SkippedKey, value ?? "");
    }

    public string? PendingNotes
    {
        get => Value(NotesKey);
        set => set(NotesKey, value ?? "");
    }

    public string? PendingNotesVersion
    {
        get => Value(NotesVersionKey);
        set => set(NotesVersionKey, value ?? "");
    }

    public bool? NightlyBuilds
    {
        get => ParseNightly(get(NightlyKey));
        set => set(NightlyKey, value switch { true => "1", false => "0", null => "" });
    }

    /// <summary><c>update.nightly</c>'s value as the setting: "1" on, "0" off, anything else follows the install.</summary>
    public static bool? ParseNightly(string? value) => value switch { "1" => true, "0" => false, _ => null };

    public void Save() => save?.Invoke();

    private string? Value(string key) => get(key) is { Length: > 0 } v ? v : null;
}
