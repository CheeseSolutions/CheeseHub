using System.Text.Json.Nodes;

namespace CheeseSolutions.Build.Doctor;

/// <summary>
/// The app manifest, cheese.json (ADR 0013). Doctor reads only <c>exceptions</c>: check id → the written reason a
/// finding is accepted. Other keys are left for later commands.
/// </summary>
internal sealed class CheeseJson
{
    public const string FileName = "cheese.json";

    public IReadOnlyDictionary<string, string> Exceptions { get; private init; } = new Dictionary<string, string>();

    /// <summary>Null and a message when the file exists but cannot be used.</summary>
    public static (CheeseJson? Manifest, string? Problem) Load(Repo repo)
    {
        if (!repo.Exists(FileName))
        {
            return (new CheeseJson(), null);
        }
        if (repo.Json(FileName) is not JsonObject root)
        {
            return (null, $"{FileName} is not a JSON object.");
        }
        var exceptions = new Dictionary<string, string>(StringComparer.Ordinal);
        if (root["exceptions"] is { } node)
        {
            if (node is not JsonObject map)
            {
                return (null, $"{FileName}: \"exceptions\" must map check ids to reasons.");
            }
            foreach (var (id, value) in map)
            {
                var reason = value is JsonValue v && v.TryGetValue<string>(out var s) ? s.Trim() : "";
                if (reason.Length == 0)
                {
                    return (null, $"{FileName}: the exception for \"{id}\" needs a written reason.");
                }
                exceptions[id] = reason;
            }
        }
        return (new CheeseJson { Exceptions = exceptions }, null);
    }
}
