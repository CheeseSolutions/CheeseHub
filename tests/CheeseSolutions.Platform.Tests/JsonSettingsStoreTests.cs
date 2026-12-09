using System.Text.Json.Serialization;

namespace CheeseSolutions.Platform.Tests;

public sealed class TestSettings
{
    public int Version { get; set; } = 1;

    public string Theme { get; set; } = "System";
}

[JsonSerializable(typeof(TestSettings))]
internal sealed partial class TestJsonContext : JsonSerializerContext;

public sealed class JsonSettingsStoreTests
{
    [Fact]
    public void A_missing_file_gives_defaults_and_is_new()
    {
        using var dir = new TempDir();
        var store = JsonSettingsStore.Load(dir["config/settings.json"], TestJsonContext.Default.TestSettings);
        Assert.True(store.IsNew);
        Assert.Null(store.LoadProblem);
        Assert.Equal("System", store.Settings.Theme);
        Assert.False(File.Exists(dir["config/settings.json"]));
    }

    [Fact]
    public void Saved_settings_load_again_without_a_temp_file_left()
    {
        using var dir = new TempDir();
        var path = dir["config/settings.json"];
        var store = JsonSettingsStore.Load(path, TestJsonContext.Default.TestSettings);
        store.Settings.Theme = "Dark";
        Assert.True(store.Save());

        var again = JsonSettingsStore.Load(path, TestJsonContext.Default.TestSettings);
        Assert.False(again.IsNew);
        Assert.Equal("Dark", again.Settings.Theme);
        Assert.False(File.Exists(path + ".tmp"));
    }

    [Fact]
    public void A_broken_file_gives_defaults_and_is_kept_aside()
    {
        using var dir = new TempDir();
        var path = dir["settings.json"];
        File.WriteAllText(path, "{ not json");

        var store = JsonSettingsStore.Load(path, TestJsonContext.Default.TestSettings);

        Assert.False(store.IsNew);
        Assert.NotNull(store.LoadProblem);
        Assert.Equal("System", store.Settings.Theme);
        Assert.Equal("{ not json", File.ReadAllText(path + ".broken"));
        Assert.False(File.Exists(path));
    }

    [Fact]
    public void A_read_only_store_never_writes()
    {
        using var dir = new TempDir();
        var path = dir["settings.json"];
        File.WriteAllText(path, """{"Theme":"Light"}""");

        var store = JsonSettingsStore.Load(path, TestJsonContext.Default.TestSettings, readOnly: true);
        store.Settings.Theme = "Dark";
        store.Save();

        Assert.Equal("""{"Theme":"Light"}""", File.ReadAllText(path));
        Assert.Null(store.FilePath);
    }

    [Fact]
    public void An_in_memory_store_keeps_the_given_settings()
    {
        var settings = new TestSettings { Theme = "Dark" };
        var store = JsonSettingsStore.InMemory(TestJsonContext.Default.TestSettings, settings);
        Assert.Same(settings, store.Settings);
        Assert.True(store.Save());
    }
}
