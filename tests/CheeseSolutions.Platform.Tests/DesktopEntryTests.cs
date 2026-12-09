namespace CheeseSolutions.Platform.Tests;

public sealed class DesktopEntryTests
{
    private static readonly DesktopEntryInfo Info = new(
        "io.github.CheeseSolutions.CheeseTest", "cheesetest.desktop", "CheeseTest", "Test app", "A test", "Development;", "test;")
    {
        FormerAppIds = ["io.github.Old.CheeseTest"],
        ExtraLines = ["MimeType=application/x-cheesetest;"],
    };

    [Theory]
    [InlineData("/opt/CheeseTest.AppImage", "/opt/CheeseTest.AppImage %F")]
    [InlineData("/home/a b/CheeseTest.AppImage", "\"/home/a b/CheeseTest.AppImage\" %F")]
    [InlineData("/home/a$b/x", "\"/home/a\\\\$b/x\" %F")]
    [InlineData("/home/100%/x", "/home/100%%/x %F")]
    public void Exec_lines_follow_the_desktop_entry_quoting(string program, string expected) =>
        Assert.Equal(expected, DesktopEntry.ExecLine(program));

    [Fact]
    public void Exec_arguments_can_be_left_out() =>
        Assert.Equal("\"/a b/x\"", DesktopEntry.ExecLine("/a b/x", ""));

    [Fact]
    public void Register_removes_an_entry_left_under_a_former_app_id()
    {
        using var dir = new TempDir();
        Directory.CreateDirectory(dir["applications"]);
        File.WriteAllText(dir["applications/io.github.Old.CheeseTest.desktop"], "old");
        var info = Info with { FileName = "io.github.CheeseSolutions.CheeseTest.desktop", ExecArguments = "" };

        DesktopEntry.Register(info, "/opt/CheeseTest.AppImage", dir.Path, [1]);

        Assert.False(File.Exists(dir["applications/io.github.Old.CheeseTest.desktop"]));
        Assert.Contains("Exec=/opt/CheeseTest.AppImage\n", File.ReadAllText(DesktopEntry.DesktopFilePath(info, dir.Path)), StringComparison.Ordinal);
        Assert.Equal(DesktopEntryStatus.Current, DesktopEntry.Check(info, "/opt/CheeseTest.AppImage", dir.Path));
    }

    [Fact]
    public void Not_an_AppImage_is_not_applicable()
    {
        using var dir = new TempDir();
        Assert.Equal(DesktopEntryStatus.NotApplicable, DesktopEntry.Check(Info, null, dir.Path));
    }

    [Fact]
    public void Register_writes_the_entry_and_icon_and_removes_former_icons()
    {
        using var dir = new TempDir();
        var icons = dir["icons/hicolor/512x512/apps"];
        Directory.CreateDirectory(icons);
        File.WriteAllText(Path.Combine(icons, "io.github.Old.CheeseTest.png"), "old");
        Assert.Equal(DesktopEntryStatus.Missing, DesktopEntry.Check(Info, "/opt/CheeseTest.AppImage", dir.Path));

        DesktopEntry.Register(Info, "/opt/CheeseTest.AppImage", dir.Path, [1, 2, 3]);

        Assert.Equal(DesktopEntryStatus.Current, DesktopEntry.Check(Info, "/opt/CheeseTest.AppImage", dir.Path));
        Assert.Equal(DesktopEntryStatus.Stale, DesktopEntry.Check(Info, "/opt/Moved.AppImage", dir.Path));
        Assert.Equal(DesktopEntryStatus.Outdated, DesktopEntry.Check(Info with { Comment = "Changed" }, "/opt/CheeseTest.AppImage", dir.Path));
        Assert.False(File.Exists(Path.Combine(icons, "io.github.Old.CheeseTest.png")));
        var text = File.ReadAllText(DesktopEntry.DesktopFilePath(Info, dir.Path));
        Assert.Contains("StartupWMClass=io.github.CheeseSolutions.CheeseTest\n", text, StringComparison.Ordinal);
        Assert.Contains("MimeType=application/x-cheesetest;\n", text, StringComparison.Ordinal);
    }
}
