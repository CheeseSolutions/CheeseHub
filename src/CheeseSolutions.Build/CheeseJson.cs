using System.Text.Json;
using System.Text.Json.Nodes;
using CheeseSolutions.Build.Doctor;

namespace CheeseSolutions.Build;

/// <summary>
/// The app manifest, cheese.json in the repo root (ADR 0013, ADR 0014):
/// <list type="bullet">
/// <item><c>exceptions</c>: doctor check id → the written reason a finding is accepted.</item>
/// <item><c>app.project</c>: the app project that <c>publish</c> and <c>package</c> build.</item>
/// <item><c>app.id</c>: the app id (desktop file, metainfo, icon names, macOS bundle id).</item>
/// <item><c>app.packId</c>: the Velopack package id, every install's update identity (default: CheeseAppName).</item>
/// <item><c>app.linuxName</c>: the Linux package and command name (default: CheeseAppName in lower case).</item>
/// <item><c>app.categories</c>: the AppImage's desktop categories, e.g. <c>Development</c>.</item>
/// <item><c>rids</c>: the RIDs the app ships (default: all six of packaging-distribution.md).</item>
/// <item><c>sizeBudgetMB</c>: RID → the most the publish folder may weigh, in MB (10^6 bytes).</item>
/// <item><c>distroProperties</c>: MSBuild properties for builds that a package manager updates, over the defaults
/// (<c>CheeseUpdater=false</c>: the package manager updates them, not the app).</item>
/// <item><c>app.repo</c>: the GitHub repo <c>owner/name</c> the README links to (default: CheeseSolutions/CheeseAppName).</item>
/// <item><c>channels</c>: the live install channels and their ids (winget, homebrew, flatpak, flathub, aur, apt), for the
/// README. The suite's apt repo and Flatpak repo carry every app, so <c>apt</c> (the Linux name) and <c>flatpak</c> (the
/// app id, when <c>packaging/flatpak/&lt;app-id&gt;.yml.in</c> exists) are there by default; an empty id leaves one out.</item>
/// </list>
/// Other keys are left for later commands.
/// </summary>
internal sealed class CheeseJson
{
    public const string FileName = "cheese.json";

    /// <summary>The distro build's properties unless cheese.json says otherwise.</summary>
    public static readonly IReadOnlyDictionary<string, string> DefaultDistroProperties = new Dictionary<string, string> { ["CheeseUpdater"] = "false" };

    public static readonly IReadOnlyList<string> DefaultRids = ["linux-x64", "linux-arm64", "win-x64", "win-arm64", "osx-arm64", "osx-x64"];

    public IReadOnlyDictionary<string, string> Exceptions { get; private init; } = new Dictionary<string, string>();

    public string? AppProject { get; private init; }

    public string? AppId { get; private init; }

    public string? PackId { get; private init; }

    public string? LinuxName { get; private init; }

    public string? Categories { get; private init; }

    public IReadOnlyList<string> Rids { get; private init; } = DefaultRids;

    public IReadOnlyDictionary<string, double> SizeBudgetMB { get; private init; } = new Dictionary<string, double>();

    public IReadOnlyDictionary<string, string> DistroProperties { get; private init; } = DefaultDistroProperties;

    public string? AppRepo { get; private init; }

    /// <summary>The channels cheese.json names; an empty id leaves out a default one. <see cref="LiveChannels"/> adds the defaults.</summary>
    public IReadOnlyDictionary<string, string> Channels { get; private init; } = new Dictionary<string, string>();

    /// <summary>The live install channels: the suite's apt and Flatpak repos by default, then cheese.json's, minus the empty ones.</summary>
    public IReadOnlyDictionary<string, string> LiveChannels(Repo repo, string appName) => LiveChannels(appName, repo.Exists);

    /// <summary>As <see cref="LiveChannels(Repo, string)"/>, with the repo's files behind <paramref name="exists"/> (the site reads them from GitHub).</summary>
    public IReadOnlyDictionary<string, string> LiveChannels(string appName, Func<string, bool> exists)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal) { ["apt"] = LinuxName ?? appName.ToLowerInvariant() };
        if (AppId is { } id && exists($"packaging/flatpak/{id}.yml.in"))
        {
            result["flatpak"] = id;
        }
        foreach (var (channel, value) in Channels)
        {
            result[channel] = value;
        }
        return result.Where(c => c.Value.Length > 0).ToDictionary(StringComparer.Ordinal);
    }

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
        try
        {
            return (Parse(root), null);
        }
        catch (FormatException e)
        {
            return (null, $"{FileName}: {e.Message}");
        }
    }

    /// <summary>Loads the manifest for a command other than doctor; a manifest that cannot be used is an error.</summary>
    public static CheeseJson LoadOrThrow(string root)
    {
        var (manifest, problem) = Load(new Repo(root));
        return manifest ?? throw new CommandException(problem!);
    }

    /// <summary>A cheese.json's text, or null when it is not a usable manifest.</summary>
    public static CheeseJson? Parse(string text)
    {
        try
        {
            return JsonNode.Parse(text) is JsonObject root ? Parse(root) : null;
        }
        catch (Exception e) when (e is JsonException or FormatException or InvalidOperationException)
        {
            return null;
        }
    }

    private static CheeseJson Parse(JsonObject root)
    {
        var exceptions = Strings(root["exceptions"], "\"exceptions\" must map check ids to reasons");
        foreach (var (id, reason) in exceptions)
        {
            if (reason.Trim().Length == 0)
            {
                throw new FormatException($"the exception for \"{id}\" needs a written reason.");
            }
        }

        var app = root["app"] switch
        {
            null => [],
            JsonObject o => o,
            _ => throw new FormatException("\"app\" must be an object."),
        };
        string? AppString(string key) => app[key] is { } n ? String(n, $"\"app.{key}\" must be a non-empty string") : null;
        var linuxName = AppString("linuxName");
        if (linuxName is not null && !linuxName.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c is '-' or '.' or '+'))
        {
            throw new FormatException("\"app.linuxName\" must be a lower-case package name.");
        }

        var repo = AppString("repo");
        if (repo is not null && (repo.Split('/') is not [{ Length: > 0 }, { Length: > 0 }] || repo.Contains(' ', StringComparison.Ordinal)))
        {
            throw new FormatException("\"app.repo\" must be a GitHub repo, owner/name.");
        }
        var channels = Strings(root["channels"], "\"channels\" must map install channels to their ids");
        foreach (var (channel, id) in channels)
        {
            if (!Readme.ReadmeBlocks.ChannelNames.Contains(channel))
            {
                throw new FormatException($"unknown channel \"{channel}\" in \"channels\" (known: {string.Join(", ", Readme.ReadmeBlocks.ChannelNames)}).");
            }
            if (id.Length == 0 && channel is not ("apt" or "flatpak"))
            {
                throw new FormatException($"the channel \"{channel}\" needs its id.");
            }
        }

        var rids = DefaultRids;
        if (root["rids"] is { } r)
        {
            rids = r is JsonArray array && array.Count > 0
                ? [.. array.Select(n => String(n ?? throw new FormatException("\"rids\" must not hold null."), "\"rids\" must be a list of RIDs"))]
                : throw new FormatException("\"rids\" must be a non-empty list of RIDs.");
        }

        var budgets = new Dictionary<string, double>(StringComparer.Ordinal);
        if (root["sizeBudgetMB"] is { } b)
        {
            if (b is not JsonObject map)
            {
                throw new FormatException("\"sizeBudgetMB\" must map RIDs to sizes in MB.");
            }
            foreach (var (rid, value) in map)
            {
                budgets[rid] = value is JsonValue v && v.TryGetValue<double>(out var mb) && mb > 0
                    ? mb
                    : throw new FormatException($"the size budget for {rid} must be a positive number of MB.");
                if (!rids.Contains(rid))
                {
                    throw new FormatException($"the size budget names {rid}, which is not in \"rids\".");
                }
            }
        }

        return new CheeseJson
        {
            Exceptions = exceptions,
            AppProject = AppString("project"),
            AppId = AppString("id"),
            PackId = AppString("packId"),
            LinuxName = linuxName,
            Categories = AppString("categories"),
            Rids = rids,
            SizeBudgetMB = budgets,
            DistroProperties = DefaultDistroProperties.Concat(Strings(root["distroProperties"], "\"distroProperties\" must map MSBuild properties to values"))
                .GroupBy(p => p.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Last().Value, StringComparer.Ordinal),
            AppRepo = repo,
            Channels = channels,
        };
    }

    private static Dictionary<string, string> Strings(JsonNode? node, string problem)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        if (node is null)
        {
            return result;
        }
        if (node is not JsonObject map)
        {
            throw new FormatException(problem + ".");
        }
        foreach (var (key, value) in map)
        {
            result[key] = value switch
            {
                JsonValue v when v.GetValueKind() is JsonValueKind.String => v.GetValue<string>().Trim(),
                JsonValue v when v.GetValueKind() is JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False => v.ToJsonString(),
                _ => throw new FormatException($"{problem}; \"{key}\" is not a single value."),
            };
        }
        return result;
    }

    private static string String(JsonNode node, string problem) =>
        node is JsonValue v && v.TryGetValue<string>(out var s) && s.Trim().Length > 0 ? s.Trim() : throw new FormatException(problem + ".");
}
