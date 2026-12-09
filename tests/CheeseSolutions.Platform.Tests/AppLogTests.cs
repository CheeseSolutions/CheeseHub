using Microsoft.Extensions.Logging;

namespace CheeseSolutions.Platform.Tests;

public sealed partial class AppLogTests
{
    [Fact]
    public void Writes_a_dated_file_in_the_logs_folder()
    {
        using var dir = new TempDir();
        var logs = dir["logs"];
        using (var factory = AppLog.Create("CheeseTest", logs))
        {
            var log = factory.CreateLogger("Tests");
            Started(log, "1.2.3");
            Failed(log, new InvalidOperationException("boom"));
        }

        var file = Assert.Single(Directory.GetFiles(logs));
        Assert.StartsWith("cheesetest-", Path.GetFileName(file), StringComparison.Ordinal);
        var text = File.ReadAllText(file);
        Assert.Contains("[INF] Tests: Started 1.2.3", text, StringComparison.Ordinal);
        Assert.Contains("[ERR] Tests: Failed", text, StringComparison.Ordinal);
        Assert.Contains("System.InvalidOperationException: boom", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Levels_below_the_minimum_are_left_out()
    {
        using var dir = new TempDir();
        using (var factory = AppLog.Create("CheeseTest", dir.Path, new AppLogOptions { MinimumLevel = LogLevel.Warning }))
        {
            var log = factory.CreateLogger("Tests");
            Started(log, "1.2.3");
        }

        var text = string.Concat(Directory.GetFiles(dir.Path).Select(File.ReadAllText));
        Assert.DoesNotContain("Started", text, StringComparison.Ordinal);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Started {Version}")]
    private static partial void Started(ILogger log, string version);

    [LoggerMessage(Level = LogLevel.Error, Message = "Failed")]
    private static partial void Failed(ILogger log, Exception ex);
}
