using CheeseTemplateApp.App;

namespace CheeseTemplateApp.App.Tests;

/// <summary>The app's composition, in a temporary home folder (never the user's settings).</summary>
public sealed class AppMainTests : IDisposable
{
    private readonly string _home = Directory.CreateTempSubdirectory("cheesetemplateapp-tests-").FullName;

    private AppPaths Paths => new(Path.Combine(_home, "config"), Path.Combine(_home, "data"), Path.Combine(_home, "cache"), Path.Combine(_home, "logs"));

    [Fact]
    public async Task Starts_runs_and_keeps_its_settings()
    {
        using (var app = AppMain.Start(Paths, new NoUpdateService()))
        {
            Assert.True(app.Settings.IsNew);
            Assert.Equal(0, await app.RunAsync(TestContext.Current.CancellationToken));
            app.Settings.Settings.Theme = "Light";
        }

        using (var again = AppMain.Start(Paths, new NoUpdateService()))
        {
            Assert.False(again.Settings.IsNew);
            Assert.Equal("Light", again.Settings.Settings.Theme);
        }
        Assert.NotEmpty(Directory.GetFiles(Path.Combine(_home, "logs")));
    }

    public void Dispose() => Directory.Delete(_home, recursive: true);
}
