using CheeseSolutions.Build.Site;

namespace CheeseSolutions.Build.Tests;

/// <summary>cheese site build: the install options per platform and the page.</summary>
public sealed class SiteTests : IDisposable
{
    private static readonly (string Name, string Url, long Size)[] Assets =
    [.. new[]
    {
        "CheeseTest-win-x64-Setup.exe", "CheeseTest-win-arm64-Setup.exe", "CheeseTest-win-x64-Portable.zip",
        "CheeseTest-1.2.0-osx-arm64.dmg", "CheeseTest-1.2.0-osx-x64.dmg", "CheeseTest-1.2.0-osx-arm64-delta.nupkg",
        "CheeseTest-linux-x64.AppImage", "cheesetest_1.2.0_amd64.deb", "cheesetest-1.2.0-1.aarch64.rpm", "cheesetest-1.2.0-linux-x64.tar.gz",
    }.Select((n, i) => (n, "https://example.test/" + n, 40_000_000L + i))];

    private readonly string _root = Directory.CreateTempSubdirectory("cheese-site-").FullName;
    private readonly StringWriter _output = new();
    private readonly StringWriter _error = new();

    public void Dispose()
    {
        _output.Dispose();
        _error.Dispose();
        Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void Live_channels_come_first_on_their_platform()
    {
        var options = SiteCommand.Options("CheeseTest", "CheeseSolutions/CheeseTest",
            new Dictionary<string, string> { ["winget"] = "CheeseSolutions.CheeseTest", ["flatpak"] = "io.github.CheeseSolutions.CheeseTest", ["apt"] = "cheesetest" }, Assets);

        Assert.Equal(["winget", "Installer", "Portable zip"], options["windows"].Select(o => o.Title));
        Assert.Equal("winget install CheeseSolutions.CheeseTest", options["windows"][0].Command);
        Assert.Equal(["Flatpak", "AppImage", "apt / dnf repository", "Packages and archives"], options["linux"].Select(o => o.Title));
        Assert.Equal("flatpak install --user https://cheesesolutions.github.io/flatpak/io.github.CheeseSolutions.CheeseTest.flatpakref", options["linux"][0].Command);
        Assert.Equal("flatpak update io.github.CheeseSolutions.CheeseTest", options["linux"][0].UpdateCommand);
        Assert.Null(options["windows"][0].UpdateCommand);
    }

    [Fact]
    public void Without_channels_the_release_files_are_the_options()
    {
        var options = SiteCommand.Options("CheeseTest", "CheeseSolutions/CheeseTest", new Dictionary<string, string>(), Assets);

        Assert.Equal("Installer", options["windows"][0].Title);
        Assert.Equal(["x64", "ARM64"], options["windows"][0].Downloads.Select(d => d.Label));
        Assert.Equal(["Apple silicon", "Intel"], options["macos"][0].Downloads.Select(d => d.Label));
        Assert.Equal("AppImage", options["linux"][0].Title);
        Assert.Equal([".deb x64", ".rpm ARM64", ".tar.gz x64"], options["linux"][^1].Downloads.Select(d => $"{d.Format} {d.Label}"));
    }

    [Fact]
    public void A_platform_without_files_is_left_out()
    {
        var options = SiteCommand.Options("CheeseTest", "r", new Dictionary<string, string>(), [("CheeseTest-linux-x64.AppImage", "u", 0L)]);

        Assert.Equal(["linux"], options.Keys);
    }

    [Theory]
    [InlineData(0, null)]
    [InlineData(1_234, "1 kB")]
    [InlineData(999_499, "999 kB")]
    [InlineData(3_456_789, "3.5 MB")]
    [InlineData(41_300_000, "41 MB")]
    [InlineData(1_250_000_000, "1.3 GB")]
    public void Sizes_read_like_a_download_page(long bytes, string? text) => Assert.Equal(text, SiteCommand.SizeText(bytes));

    [Theory]
    [InlineData("<div align=\"center\">\n  <img src=\"packaging/icon/icon.svg\" width=\"128\" alt=\"x\">", "packaging/icon/icon.svg")]
    [InlineData("<img width=\"128\" src=\"./src/App/Assets/icon.png\">", "src/App/Assets/icon.png")]
    [InlineData("<img src=\"https://img.shields.io/x\">", null)]
    [InlineData("no image", null)]
    public void The_icon_is_the_readme_s_first_image(string readme, string? path) => Assert.Equal(path, SiteCommand.IconPath(readme));

    [Fact]
    public void Channels_reads_cheese_json_and_tolerates_bad_json()
    {
        Assert.Equal("cheese-test", SiteCommand.Channels("""{ "channels": { "apt": "cheese-test" } }""", "CheeseTest", _ => false)["apt"]);
        Assert.Equal("cheesetest", SiteCommand.Channels("{}", "CheeseTest", _ => false)["apt"]);
        Assert.Equal("io.x.CheeseTest", SiteCommand.Channels("""{ "app": { "id": "io.x.CheeseTest" } }""", "CheeseTest",
            p => p == "packaging/flatpak/io.x.CheeseTest.yml.in")["flatpak"]);
        Assert.Empty(SiteCommand.Channels("{ not json", "CheeseTest", _ => true));
        Assert.Empty(SiteCommand.Channels(null, "CheeseTest", _ => true));
    }

    [Fact]
    public void The_theme_comes_from_the_suite_tokens()
    {
        var css = SiteCommand.ThemeCss();

        Assert.Contains($"--bg:{CheeseSolutions.Theme.Tokens.Dark.Background.ToHex()}", css, StringComparison.Ordinal);
        Assert.Contains("@media (prefers-color-scheme: light){:root:not([data-theme]){--bg:#ffffff", css, StringComparison.Ordinal);
        Assert.Contains("@media (prefers-contrast: more){:root:not([data-theme]){--bg:#000000", css, StringComparison.Ordinal);
        Assert.Contains(":root[data-theme=high-contrast]{", css, StringComparison.Ordinal);
        Assert.Contains("--rose:#be185d", css, StringComparison.Ordinal);
        Assert.Contains(".accent-blue{--accent:var(--blue)", css, StringComparison.Ordinal);
        Assert.Equal(CheeseSolutions.Theme.SuiteAccent.Amber, SiteCommand.AccentOf("unknown"));
    }

    [Fact]
    public void Build_writes_a_page_with_every_platform_and_skips_on_hold_apps()
    {
        File.WriteAllText(Path.Combine(_root, "fleet.json"), """
            { "apps": [
              { "name": "CheeseTest", "repo": "https://github.com/CheeseSolutions/CheeseTest", "summary": "A <test> app", "accent": "blue", "status": "migrating" },
              { "name": "Held", "repo": "https://github.com/CheeseSolutions/Held", "status": "on-hold" }
            ] }
            """);
        var runner = new FakeRunner(_root)
        {
            OnCapture = spec => spec.Args[1] switch
            {
                var a when a.EndsWith("/releases/latest", StringComparison.Ordinal) => (0, $$"""
                    { "tag_name": "v1.2.0", "published_at": "2026-12-10T11:00:00Z", "assets": [
                    {{string.Join(",\n", Assets.Select(x => $"{{ \"name\": \"{x.Name}\", \"browser_download_url\": \"{x.Url}\", \"size\": {x.Size} }}"))}} ] }
                    """),
                var a when a.EndsWith("/cheese.json", StringComparison.Ordinal) => (0, """{ "channels": { "flatpak": "io.github.CheeseSolutions.CheeseTest" } }"""),
                var a when a.Contains("/README.md?ref=v1.2.0", StringComparison.Ordinal) => (0, "<img src=\"packaging/icon/icon.svg\">"),
                _ => (1, ""),
            },
        };

        Assert.Equal(0, Cli.Run(["site", "build", "--fleet", "fleet.json", "-o", "site"], new(_root, _output, _error, runner, TimeProvider.System, Environment: _ => null)));

        var html = File.ReadAllText(Path.Combine(_root, "site", "index.html"));
        Assert.Contains("A &lt;test&gt; app", html, StringComparison.Ordinal);
        Assert.Contains("https://raw.githubusercontent.com/CheeseSolutions/CheeseTest/v1.2.0/packaging/icon/icon.svg", html, StringComparison.Ordinal);
        Assert.Contains("class=\"app accent-blue\"", html, StringComparison.Ordinal);
        Assert.Contains("<select id=\"theme\"", html, StringComparison.Ordinal);
        Assert.Contains("data-os=\"windows\"", html, StringComparison.Ordinal);
        Assert.Contains("data-os=\"macos\"", html, StringComparison.Ordinal);
        Assert.Contains("io.github.CheeseSolutions.CheeseTest.flatpakref", html, StringComparison.Ordinal);
        Assert.Contains("<span class=\"verb\">Update</span><code>flatpak update io.github.CheeseSolutions.CheeseTest</code>", html, StringComparison.Ordinal);
        Assert.Contains("x64<span class=\"size\">40 MB</span></a>", html, StringComparison.Ordinal);
        Assert.Contains("<tr><th scope=\"row\">.deb</th><td><a class=\"dl\" data-arch=\"x64\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Held", html, StringComparison.Ordinal);
        Assert.DoesNotContain("delta.nupkg", html, StringComparison.Ordinal);
        Assert.True(File.Exists(Path.Combine(_root, "site", ".nojekyll")));
    }
}
