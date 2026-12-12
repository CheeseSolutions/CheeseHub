using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;

namespace CheeseSolutions.Platform;

/// <summary>
/// A settings object kept in one JSON file (config-paths.md): System.Text.Json source generation, written through a
/// temp file and a rename so a crash mid-write cannot leave half a file. Give the settings type a <c>Version</c>
/// property for later format changes.
/// </summary>
/// <remarks>
/// A file that cannot be read starts the app with defaults instead of stopping it; the broken file is kept next to
/// it as <c>&lt;name&gt;.broken</c> and <see cref="LoadProblem"/> says why, for the log.
/// </remarks>
public sealed class JsonSettingsStore<T>
    where T : class, new()
{
    private readonly string? _path;
    private readonly JsonTypeInfo<T> _type;

    internal JsonSettingsStore(string? path, JsonTypeInfo<T> type, T settings, bool isNew, string? loadProblem)
    {
        _path = path;
        _type = type;
        Settings = settings;
        IsNew = isNew;
        LoadProblem = loadProblem;
    }

    public T Settings { get; }

    /// <summary>The file did not exist: a first start (or one after a reset). Fill in migrated values, then save.</summary>
    public bool IsNew { get; }

    /// <summary>Why the file could not be read; null when it was read or did not exist.</summary>
    public string? LoadProblem { get; }

    /// <summary>The file, or null for an in-memory store.</summary>
    public string? FilePath => _path;

    /// <summary>Writes the settings. Returns false when that failed: losing a setting is better than crashing.</summary>
    public bool Save()
    {
        if (_path is null) return true;
        var temp = _path + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
            File.WriteAllText(temp, JsonSerializer.Serialize(Settings, _type));
            File.Move(temp, _path, overwrite: true);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    internal static void KeepBroken(string path)
    {
        try
        {
            File.Move(path, path + ".broken", overwrite: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The next save overwrites it then.
        }
    }
}

/// <summary>Creates <see cref="JsonSettingsStore{T}"/>s.</summary>
public static class JsonSettingsStore
{
    /// <summary>
    /// Reads <paramref name="path"/>; defaults when it is missing or broken. <paramref name="readOnly"/>: never writes.
    /// <paramref name="migrate"/> may change the file's JSON object before it is read (an older format: e.g.
    /// <c>UpdateSettings.MoveFromTopLevel</c>) and returns whether it did; a changed file is written back at once.
    /// </summary>
    public static JsonSettingsStore<T> Load<T>(string path, JsonTypeInfo<T> type, bool readOnly = false, Func<JsonObject, bool>? migrate = null)
        where T : class, new()
    {
        ArgumentNullException.ThrowIfNull(type);
        if (!File.Exists(path)) return new JsonSettingsStore<T>(readOnly ? null : path, type, new T(), isNew: true, null);
        string? problem;
        try
        {
            var text = File.ReadAllText(path);
            var migrated = false;
            if (migrate is not null && JsonNode.Parse(text) is JsonObject root && migrate(root))
            {
                text = root.ToJsonString();
                migrated = true;
            }
            if (JsonSerializer.Deserialize(text, type) is { } settings)
            {
                var store = new JsonSettingsStore<T>(readOnly ? null : path, type, settings, isNew: false, null);
                if (migrated)
                {
                    store.Save();
                }
                return store;
            }
            problem = "the file holds null";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException)
        {
            problem = e.Message;
        }
        if (!readOnly) JsonSettingsStore<T>.KeepBroken(path);
        return new JsonSettingsStore<T>(readOnly ? null : path, type, new T(), isNew: false, $"Could not read {path}: {problem}; using defaults");
    }

    /// <summary>Settings that are never written (UI tests, snapshot runs).</summary>
    public static JsonSettingsStore<T> InMemory<T>(JsonTypeInfo<T> type, T? settings = null)
        where T : class, new() =>
        new JsonSettingsStore<T>(null, type, settings ?? new T(), isNew: settings is null, null);
}
