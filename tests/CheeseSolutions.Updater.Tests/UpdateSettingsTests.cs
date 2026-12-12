using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace CheeseSolutions.Updater.Tests;

public sealed class AppSettingsWithUpdates
{
    public string Theme { get; set; } = "System";

    public UpdateSettings Updates { get; set; } = new();
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(AppSettingsWithUpdates))]
internal sealed partial class CamelJsonContext : JsonSerializerContext;

public sealed class UpdateSettingsTests
{
    [Fact]
    public void Bind_reads_and_writes_the_settings_and_saves_through_the_app()
    {
        var settings = new UpdateSettings();
        var saves = 0;
        var state = settings.Bind(() => saves++);

        Assert.True(state.CheckForUpdates);
        state.SkippedVersion = "1.2.0";
        state.NightlyBuilds = true;
        state.PendingNotes = "- New";
        state.PendingNotesVersion = "1.3.0";
        state.CheckForUpdates = false;
        state.Save();

        Assert.Equal(("1.2.0", true, "- New", "1.3.0", false, 1),
            (settings.SkippedVersion, settings.NightlyBuilds, settings.PendingNotes, settings.PendingNotesVersion, settings.CheckForUpdates, saves));
    }

    [Fact]
    public void Top_level_fields_move_into_the_updates_object_with_the_naming_policy()
    {
        var root = JsonNode.Parse("""{ "theme": "Dark", "checkForUpdates": false, "skippedVersion": "1.2.0", "nightlyBuilds": true }""")!.AsObject();

        Assert.True(UpdateSettings.MoveFromTopLevel(root, "updates", JsonNamingPolicy.CamelCase));
        var settings = JsonSerializer.Deserialize(root.ToJsonString(), CamelJsonContext.Default.AppSettingsWithUpdates)!;

        Assert.Equal("Dark", settings.Theme);
        Assert.False(settings.Updates.CheckForUpdates);
        Assert.Equal("1.2.0", settings.Updates.SkippedVersion);
        Assert.True(settings.Updates.NightlyBuilds);
        Assert.False(root.ContainsKey("checkForUpdates"));
    }

    [Fact]
    public void Old_names_are_mapped_and_a_present_updates_object_is_left_alone()
    {
        var root = JsonNode.Parse("""{ "PendingChangelog": "- Fixes", "PendingChangelogVersion": "0.9.0" }""")!.AsObject();
        var oldNames = new Dictionary<string, string> { ["PendingNotes"] = "PendingChangelog", ["PendingNotesVersion"] = "PendingChangelogVersion" };

        Assert.True(UpdateSettings.MoveFromTopLevel(root, "Updates", oldNames: oldNames));
        Assert.Equal("- Fixes", (string?)root["Updates"]!["PendingNotes"]);
        Assert.Equal("0.9.0", (string?)root["Updates"]!["PendingNotesVersion"]);

        Assert.False(UpdateSettings.MoveFromTopLevel(root, "Updates", oldNames: oldNames));
        Assert.False(UpdateSettings.MoveFromTopLevel(JsonNode.Parse("""{ "Theme": "Dark" }""")!.AsObject(), "Updates"));
    }

    [Fact]
    public void Key_value_state_uses_the_suite_keys()
    {
        var values = new Dictionary<string, string>();
        var state = new KeyValueUpdateState(k => values.GetValueOrDefault(k), (k, v) => values[k] = v);

        Assert.True(state.CheckForUpdates);
        Assert.Null(state.NightlyBuilds);
        state.CheckForUpdates = false;
        state.NightlyBuilds = false;
        state.SkippedVersion = "1.0.0";
        state.SkippedVersion = null;

        Assert.Equal("0", values["update.check"]);
        Assert.Equal("0", values["update.nightly"]);
        Assert.Equal("", values["update.skipped"]);
        Assert.Null(state.SkippedVersion);
        Assert.False(state.NightlyBuilds);
    }

    [Fact]
    public async Task Canned_service_answers_and_records_the_calls()
    {
        var service = new CannedUpdateService(latest: new AvailableUpdate("1.2.0", "- New", "https://example.invalid"));
        var update = await service.CheckAsync(TestContext.Current.CancellationToken);
        var progress = new List<int>();
        await service.DownloadAsync(update!, progress.Add, TestContext.Current.CancellationToken);
        service.ApplyOnExit(update!);

        Assert.Equal([50, 100], progress);
        Assert.Equal(["check", "download 1.2.0", "on-exit 1.2.0"], service.Calls);

        service.ApplyFails = new IOException("busy");
        Assert.Throws<IOException>(() => service.ApplyAndRestart(update!));
    }

    [Fact]
    public async Task A_stalled_download_waits_until_cancelled()
    {
        var service = new CannedUpdateService { StallDownloadAt = 42 };
        using var cts = new CancellationTokenSource();
        var progress = 0;
        var download = service.DownloadAsync(new AvailableUpdate("1.0.0", "", ""), p => progress = p, cts.Token);

        Assert.Equal(42, progress);
        Assert.False(download.IsCompleted);
        await cts.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => download);
    }
}
