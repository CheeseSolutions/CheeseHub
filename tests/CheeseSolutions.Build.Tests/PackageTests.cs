using System.Formats.Tar;
using System.IO.Compression;
using CheeseSolutions.Build.Package;

namespace CheeseSolutions.Build.Tests;

public sealed class PackageCommandTests : IDisposable
{
    private readonly AppRepo _repo = new();
    private readonly FakeRunner _runner;
    private readonly StringWriter _output = new();
    private readonly StringWriter _error = new();
    private readonly Dictionary<string, string> _env = [];

    public PackageCommandTests()
    {
        _runner = new(_repo.Root);
        _repo.Write("cheese.json", """
            { "app": { "project": "src/CheeseTest", "id": "io.github.CheeseSolutions.CheeseTest" },
              "sizeBudgetMB": { "linux-x64": 1 },
              "distroProperties": { "CheeseTestUpdater": "false" } }
            """);
        _repo.Write("packaging/linux/io.github.CheeseSolutions.CheeseTest.desktop", "[Desktop Entry]\n");
        _repo.Write("packaging/linux/io.github.CheeseSolutions.CheeseTest.metainfo.xml", "<component><categories><category>Development</category></categories><releases><!-- @RELEASES@ --></releases></component>\n");
        _repo.Write("packaging/linux/nfpm.yaml", "name: cheesetest\n");
        _repo.Write("THIRD-PARTY-NOTICES.md", "none\n");
        foreach (var ext in new[] { "ico", "icns", "png" })
        {
            _repo.Write($"src/CheeseTest/obj/CheeseTest.{ext}", ext);
        }
    }

    public void Dispose()
    {
        _output.Dispose();
        _error.Dispose();
        _repo.Dispose();
    }

    private string Releases(string rid) => Path.Combine(_repo.Root, "artifacts", "package", rid, "releases");

    private int Package(string os, params string[] args) =>
        Cli.Run(["package", .. args], new(_repo.Root, _output, _error, _runner, TimeProvider.System, os, name => _env.GetValueOrDefault(name)));

    private List<string> Vpk() => [.. _runner.Calls.Single(c => c.Args is ["vpk", ..]).Args];

    [Fact]
    public void Linux_builds_the_appimage_the_distro_tarball_and_deb_and_rpm()
    {
        _runner.OnPath.Add("nfpm");

        Assert.Equal(0, Package("linux", "-r", "linux-x64", "--version", "1.2.3", "--notes", "LICENSE"));

        var vpk = Vpk();
        Assert.Equal("CheeseTest", FakeRunner.Value(vpk, "--packId"));
        Assert.Equal("CheeseSolutions contributors", FakeRunner.Value(vpk, "--packAuthors"));
        Assert.Equal("CheeseTest", FakeRunner.Value(vpk, "--mainExe"));
        Assert.Equal("linux-x64", FakeRunner.Value(vpk, "--channel"));
        Assert.Equal("Development", FakeRunner.Value(vpk, "--categories"));
        Assert.EndsWith("CheeseTest.png", FakeRunner.Value(vpk, "--icon"), StringComparison.Ordinal);
        Assert.EndsWith("LICENSE", FakeRunner.Value(vpk, "--releaseNotes"), StringComparison.Ordinal);

        var distro = _runner.Calls.Last(c => c.Args is ["publish", ..]).Args;
        Assert.Equal("-p:CheeseTestUpdater=false", distro[^1]);

        var tarball = Path.Combine(Releases("linux-x64"), "cheesetest-1.2.3-linux-x64.tar.gz");
        var entries = Entries(tarball);
        Assert.Contains("cheesetest-1.2.3/lib/app", entries);
        Assert.Contains("cheesetest-1.2.3/share/applications/io.github.CheeseSolutions.CheeseTest.desktop", entries);
        Assert.Contains("cheesetest-1.2.3/share/icons/hicolor/512x512/apps/io.github.CheeseSolutions.CheeseTest.png", entries);
        Assert.Contains("cheesetest-1.2.3/share/licenses/cheesetest/LICENSE", entries);
        Assert.Contains("cheesetest-1.2.3/share/licenses/cheesetest/THIRD-PARTY-NOTICES.md", entries);
        var metainfo = File.ReadAllText(Path.Combine(_repo.Root, "artifacts/package/linux-x64/distro/cheesetest-1.2.3/share/metainfo/io.github.CheeseSolutions.CheeseTest.metainfo.xml"));
        Assert.Matches("""<release version="1.2.3" date="\d{4}-\d{2}-\d{2}" />""", metainfo);

        var nfpm = _runner.Calls.Where(c => c.File == "/usr/bin/nfpm").ToList();
        Assert.Equal(["deb", "rpm"], nfpm.Select(c => FakeRunner.Value(c.Args, "--packager")));
        Assert.Equal("amd64", nfpm[0].Environment!["NFPM_ARCH"]);
        Assert.EndsWith("cheesetest-1.2.3", nfpm[0].WorkingDirectory, StringComparison.Ordinal);
        Assert.True(File.Exists(Path.Combine(Releases("linux-x64"), "app.deb")));
        Assert.Contains("cheesetest-1.2.3-linux-x64.tar.gz", _output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Without_nfpm_a_container_engine_runs_its_image()
    {
        _runner.OnPath.Add("podman");

        Assert.Equal(0, Package("linux", "-r", "linux-arm64", "--version", "1.2.3"));

        var run = _runner.Calls.First(c => c.File == "/usr/bin/podman").Args;
        Assert.Contains(PackageCommand.NfpmImage, run);
        Assert.Contains("NFPM_ARCH=arm64", run);
    }

    [Fact]
    public void Without_any_nfpm_deb_and_rpm_are_skipped_locally_and_fail_on_ci()
    {
        Assert.Equal(0, Package("linux", "-r", "linux-x64", "--version", "1.2.3"));
        Assert.Contains("skipped .deb and .rpm", _output.ToString(), StringComparison.Ordinal);

        _env["CI"] = "true";
        Assert.Equal(1, Package("linux", "-r", "linux-x64", "--version", "1.2.3"));
        Assert.Contains("no nfpm, podman or docker", _error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Windows_packs_the_exe_with_the_ico()
    {
        Assert.Equal(0, Package("win", "-r", "win-arm64", "--version", "1.2.3"));

        var vpk = Vpk();
        Assert.Equal("CheeseTest.exe", FakeRunner.Value(vpk, "--mainExe"));
        Assert.EndsWith("CheeseTest.ico", FakeRunner.Value(vpk, "--icon"), StringComparison.Ordinal);
        Assert.DoesNotContain(_runner.Calls, c => c.Args.Contains("-p:CheeseTestUpdater=false"));
        Assert.True(File.Exists(Path.Combine(Releases("win-arm64"), "CheeseTest-win-arm64-Setup.exe")));
    }

    [Fact]
    public void Macos_packs_the_bundle_and_a_signed_notarized_dmg_when_configured()
    {
        _env["VPK_SIGN_APP_IDENTITY"] = "Developer ID Application: X";
        _env["VPK_NOTARY_PROFILE"] = "notary";

        Assert.Equal(0, Package("osx", "-r", "osx-arm64", "--version", "1.2.3"));

        var vpk = Vpk();
        Assert.Equal("io.github.CheeseSolutions.CheeseTest", FakeRunner.Value(vpk, "--bundleId"));
        Assert.EndsWith("CheeseTest.icns", FakeRunner.Value(vpk, "--icon"), StringComparison.Ordinal);
        var dmg = Path.Combine(Releases("osx-arm64"), "CheeseTest-1.2.3-osx-arm64.dmg");
        Assert.Equal(
            ["ditto", "ln", "hdiutil", "codesign", "xcrun", "xcrun"],
            _runner.Calls.SkipWhile(c => c.File != "ditto").Select(c => c.File));
        Assert.EndsWith("CheeseTest-osx-arm64-Portable.zip", _runner.Calls.Single(c => c.File == "ditto").Args[2], StringComparison.Ordinal);
        Assert.True(File.Exists(dmg));
    }

    [Fact]
    public void Licences_from_the_publish_go_to_share_licenses()
    {
        _runner.PublishExtras.AddRange(["FFmpeg-COPYING.LGPLv2.1.txt", "LICENSE", "libfoo.so"]);

        Assert.Equal(0, Package("linux", "-r", "linux-x64", "--version", "1.2.3"));

        var entries = Entries(Path.Combine(Releases("linux-x64"), "cheesetest-1.2.3-linux-x64.tar.gz"));
        Assert.Contains("cheesetest-1.2.3/share/licenses/cheesetest/FFmpeg-COPYING.LGPLv2.1.txt", entries);
        Assert.DoesNotContain("cheesetest-1.2.3/share/licenses/cheesetest/libfoo.so", entries);
        // The repo's LICENSE wins over a copy in the publish.
        Assert.NotEqual("LICENSE", File.ReadAllText(Path.Combine(_repo.Root, "artifacts/package/linux-x64/distro/cheesetest-1.2.3/share/licenses/cheesetest/LICENSE")));
    }

    [Fact]
    public void The_apps_mime_types_go_to_share_mime_packages()
    {
        Assert.Equal(0, Package("linux", "-r", "linux-x64", "--version", "1.2.3"));
        Assert.DoesNotContain(Entries(Path.Combine(Releases("linux-x64"), "cheesetest-1.2.3-linux-x64.tar.gz")), e => e.Contains("/share/mime/", StringComparison.Ordinal));

        _repo.Write("packaging/linux/io.github.CheeseSolutions.CheeseTest.mime.xml", "<mime-info />\n");
        Assert.Equal(0, Package("linux", "-r", "linux-x64", "--version", "1.2.4"));
        Assert.Contains("cheesetest-1.2.4/share/mime/packages/io.github.CheeseSolutions.CheeseTest.xml",
            Entries(Path.Combine(Releases("linux-x64"), "cheesetest-1.2.4-linux-x64.tar.gz")));
    }

    [Fact]
    public void The_dmg_is_named_by_the_pack_id_like_the_other_installers()
    {
        _repo.Write("cheese.json", """{ "app": { "project": "src/CheeseTest", "id": "io.github.CheeseSolutions.CheeseTest", "packId": "OldName" } }""");

        Assert.Equal(0, Package("osx", "-r", "osx-arm64", "--version", "1.2.3"));

        Assert.Equal("OldName", FakeRunner.Value(Vpk(), "--packId"));
        Assert.True(File.Exists(Path.Combine(Releases("osx-arm64"), "OldName-1.2.3-osx-arm64.dmg")));
    }

    [Fact]
    public void A_nightly_goes_to_the_nightly_channel()
    {
        Assert.Equal(0, Package("win", "-r", "win-x64", "--version", "1.3.0-nightly.20261207"));

        Assert.Equal("win-x64-nightly", FakeRunner.Value(Vpk(), "--channel"));
    }

    [Fact]
    public void The_previous_release_is_copied_for_the_delta_but_not_listed()
    {
        _repo.Write("prev/CheeseTest-1.2.2-win-x64-full.nupkg", "old");

        Assert.Equal(0, Package("win", "-r", "win-x64", "--version", "1.2.3", "--previous", "prev"));

        Assert.True(File.Exists(Path.Combine(Releases("win-x64"), "CheeseTest-1.2.2-win-x64-full.nupkg")));
        Assert.DoesNotContain("1.2.2", _output.ToString(), StringComparison.Ordinal);
        Assert.Contains("CheeseTest-1.2.3-win-x64-full.nupkg", _output.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("linux", new[] { "-r", "win-x64", "--version", "1.2.3" }, "is packaged on win")]
    [InlineData("osx", new[] { "-r", "osx-arm64", "--version", "1.2.3", "--previous", "nope" }, "is not a folder")]
    [InlineData("win", new[] { "-r", "win-x64", "--version", "1.2" }, "not a version")]
    public void Problems_stop_before_anything_runs(string os, string[] args, string message)
    {
        Assert.Equal(1, Package(os, args));
        Assert.Contains(message, _error.ToString(), StringComparison.Ordinal);
        Assert.Empty(_runner.Calls);
    }

    [Fact]
    public void Linux_and_macos_need_the_app_id()
    {
        _repo.Write("cheese.json", """{ "app": { "project": "src/CheeseTest" } }""");

        Assert.Equal(1, Package("linux", "-r", "linux-x64", "--version", "1.2.3"));
        Assert.Contains("app.id", _error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void A_missing_desktop_file_is_named()
    {
        _repo.Delete("packaging/linux/io.github.CheeseSolutions.CheeseTest.desktop");

        Assert.Equal(1, Package("linux", "-r", "linux-x64", "--version", "1.2.3"));
        Assert.Contains("the desktop file is missing: packaging", _error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Over_the_size_budget_stops_before_packing()
    {
        _runner.PublishBytes = 2_000_000;

        Assert.Equal(1, Package("linux", "-r", "linux-x64", "--version", "1.2.3"));
        Assert.DoesNotContain(_runner.Calls, c => c.Args is ["vpk", ..]);
    }

    [Fact]
    public void Usage_errors_exit_2() => Assert.Equal(2, Package("linux", "-r", "linux-x64"));

    private static List<string> Entries(string tarball)
    {
        using var file = File.OpenRead(tarball);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var reader = new TarReader(gzip);
        var names = new List<string>();
        while (reader.GetNextEntry() is { } entry)
        {
            names.Add(entry.Name);
        }
        return names;
    }
}

public sealed class ManifestsCommandTests : IDisposable
{
    private readonly AppRepo _repo = new();
    private readonly FakeRunner _runner;
    private readonly StringWriter _output = new();
    private readonly StringWriter _error = new();

    public ManifestsCommandTests()
    {
        _runner = new(_repo.Root);
        _repo.Write("cheese.json", """{ "app": { "project": "src/CheeseTest", "linuxName": "cheese-test" } }""");
        _repo.Write("packaging/aur/PKGBUILD.in", "pkgver=@VERSION@\nsha256sums_x86_64=('@SHA256_LINUX_X64@')\n");
        _repo.Write("packaging/winget/CheeseTest.installer.yaml.in", "ReleaseDate: @DATE@\nInstallerSha256: @SHA256_WIN_X64@\n");
        _repo.Write("rel/cheese-test-1.2.3-linux-x64.tar.gz", "tarball");
        _repo.Write("rel/CheeseTest-win-x64-Setup.exe", "setup");
    }

    public void Dispose()
    {
        _output.Dispose();
        _error.Dispose();
        _repo.Dispose();
    }

    private int Manifests(params string[] args) => Cli.Run(["manifests", .. args], new(_repo.Root, _output, _error, _runner, new FixedClock()));

    private string Read(string path) => File.ReadAllText(Path.Combine(_repo.Root, "rel", "manifests", path));

    [Fact]
    public void Templates_get_the_version_date_and_checksums()
    {
        Assert.Equal(0, Manifests("--version", "1.2.3", "rel"));

        // sha256("tarball"); the winget one in upper case.
        Assert.Equal("pkgver=1.2.3\nsha256sums_x86_64=('db4b4d0d1cb480bf9aeea253771c00febe627f236765fa37d6a5614f079a3aa0')\n", Read("aur/PKGBUILD"));
        Assert.Matches("^ReleaseDate: 2026-12-07\nInstallerSha256: [0-9A-F]{64}\n$", Read("winget/CheeseTest.installer.yaml"));
    }

    [Fact]
    public void A_checksum_without_its_file_is_an_error_unless_allowed()
    {
        _repo.Write("packaging/flatpak/app.yml.in", "sha256: '@SHA256_LINUX_ARM64@'\nold: '@SHA256_X64@'\n");

        Assert.Equal(1, Manifests("--version", "1.2.3", "rel"));
        Assert.Contains("flatpak/app.yml: @SHA256_LINUX_ARM64@, @SHA256_X64@", _error.ToString(), StringComparison.Ordinal);

        Assert.Equal(0, Manifests("--version", "1.2.3", "--allow-missing", "rel"));
        Assert.Contains("warning: tokens left", _output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Usage_errors_exit_2()
    {
        Assert.Equal(2, Manifests("rel"));
        Assert.Equal(2, Manifests("--version", "1.2.3"));
        Assert.Equal(2, Manifests("--version", "1.2.3", "a", "b"));
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);
    }
}
