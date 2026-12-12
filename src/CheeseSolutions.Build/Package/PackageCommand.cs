using System.Formats.Tar;
using System.Globalization;
using System.IO.Compression;
using CheeseSolutions.Build.Changes;
using CheeseSolutions.Build.Publish;

namespace CheeseSolutions.Build.Package;

/// <summary>
/// <c>cheese package</c> (ADR 0014, packaging-distribution.md): every format of one RID, on that RID's OS (Native AOT
/// does not cross-compile between operating systems).
/// <list type="bullet">
/// <item>All: a publish within the size budget, packed by Velopack (vpk) for in-app updates, with a delta against
/// <c>--previous</c>. The channel is the RID, <c>&lt;rid&gt;-nightly</c> for a nightly version.</item>
/// <item>Linux: the AppImage; the distro tarball (built with <c>distroProperties</c>) with the desktop file, metainfo,
/// icon, licences and the app's MIME types (<c>packaging/linux/&lt;id&gt;.mime.xml</c>, if any); <c>.deb</c>/<c>.rpm</c> from it when <c>packaging/linux/nfpm.yaml</c> exists (nfpm, or its
/// container through podman/docker).</item>
/// <item>macOS: the Velopack <c>.pkg</c> and portable zip, and a <c>.dmg</c> of the same bundle.</item>
/// <item>Windows: <c>Setup.exe</c> and the portable zip.</item>
/// </list>
/// Signing goes through vpk's own environment variables (<c>VPK_SIGN_*</c>, <c>VPK_NOTARY_PROFILE</c>), so no secret
/// passes through here.
/// </summary>
internal sealed class PackageCommand(string root, TextWriter output, IProcessRunner runner, string? hostOs = null, Func<string, string?>? environment = null)
{
    /// <summary>The image used when nfpm itself is not installed.</summary>
    public const string NfpmImage = "docker.io/goreleaser/nfpm:latest";

    private readonly Func<string, string?> _env = environment ?? Environment.GetEnvironmentVariable;

    private readonly string _hostOs = hostOs ?? (OperatingSystem.IsWindows() ? "win" : OperatingSystem.IsMacOS() ? "osx" : "linux");

    public void Package(string rid, string versionText, string? notes, string? previous, string? outputFolder)
    {
        var version = Options.Version(versionText);
        var os = rid.Split('-')[0];
        var arch = rid[(os.Length + 1)..];
        if (os != _hostOs)
        {
            throw new CommandException($"{rid} is packaged on {os} (Native AOT does not cross-compile between operating systems); this is {_hostOs}.");
        }
        var manifest = CheeseJson.LoadOrThrow(root);
        var publisher = new Publisher(runner, root, manifest);
        if (!manifest.Rids.Contains(rid))
        {
            throw new CommandException($"{rid} is not one of the app's RIDs ({string.Join(", ", manifest.Rids)}; cheese.json \"rids\").");
        }
        if (os is "linux" or "osx" && manifest.AppId is null)
        {
            throw new CommandException("cheese.json has no \"app.id\" (the app id, e.g. io.github.CheeseSolutions.<App>).");
        }
        notes = notes is null ? null : Existing(notes, "--notes");
        previous = previous is null ? null : ExistingFolder(previous);

        var outDir = Prepare(outputFolder, rid);
        var releases = Path.Combine(outDir, "releases");
        Directory.CreateDirectory(releases);
        if (previous is not null)
        {
            CopyTree(previous, releases);
        }

        Run("dotnet", ["tool", "restore"]);
        var app = AppInfo.Read(runner, root, publisher.Project);
        var packId = manifest.PackId ?? app.Name;
        var channel = version.Prerelease?.StartsWith("nightly", StringComparison.Ordinal) == true ? rid + "-nightly" : rid;

        var publish = Path.Combine(outDir, "publish");
        Publisher.Report(publisher.Publish(rid, publish, version, distro: false), output);

        List<string> vpk =
        [
            "vpk", "pack", "--packId", packId, "--packVersion", version.ToString(), "--packTitle", app.Name,
            "--packAuthors", app.Authors, "--packDir", publish, "--mainExe", os == "win" ? app.AssemblyName + ".exe" : app.AssemblyName,
            "--runtime", rid, "--channel", channel, "--outputDir", releases,
        ];
        if (notes is not null)
        {
            vpk.AddRange(["--releaseNotes", notes]);
        }
        switch (os)
        {
            case "linux":
                vpk.AddRange(["--icon", Icon(app.Png, "png")]);
                // The AppImage's own desktop file: cheese.json's category, else the metainfo's first.
                if ((manifest.Categories ?? (Metainfo.Load(root, manifest.AppId!)?.Categories is [var first, ..] ? first : null)) is { } categories)
                {
                    vpk.AddRange(["--categories", categories]);
                }
                break;
            case "osx":
                vpk.AddRange(["--icon", Icon(app.Icns, "icns"), "--bundleId", manifest.AppId!]);
                break;
            default:
                vpk.AddRange(["--icon", Icon(app.Ico, "ico")]);
                break;
        }
        Run("dotnet", vpk);

        if (os == "linux")
        {
            var top = Distro(manifest, publisher, app, rid, arch, version, outDir, releases);
            Nfpm(manifest.AppId!, arch, version, top, outDir, releases);
        }
        else if (os == "osx")
        {
            Dmg(app, packId, channel, rid, version, outDir, releases);
        }

        output.WriteLine();
        foreach (var file in Directory.EnumerateFiles(releases).Order(StringComparer.Ordinal))
        {
            var name = Path.GetFileName(file);
            // Packages of earlier versions came along for the delta; they stay in their own releases.
            if (name.EndsWith(".nupkg", StringComparison.Ordinal) && !name.Contains($"-{version}-", StringComparison.Ordinal))
            {
                continue;
            }
            output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{name,-56} {new FileInfo(file).Length / 1e6,7:F1} MB"));
        }
        output.WriteLine($"output: {releases}");
    }

    /// <summary>The distro tarball <c>&lt;linuxName&gt;-&lt;version&gt;-linux-&lt;arch&gt;.tar.gz</c>; returns its folder.</summary>
    private string Distro(CheeseJson manifest, Publisher publisher, AppInfo app, string rid, string arch, SemVer version, string outDir, string releases)
    {
        var id = manifest.AppId!;
        var name = manifest.LinuxName ?? app.Name.ToLowerInvariant();
        var desktop = Existing(Path.Combine(root, "packaging", "linux", id + ".desktop"), "the desktop file");
        var metainfo = Existing(Path.Combine(root, "packaging", "linux", id + ".metainfo.xml"), "the AppStream metainfo");
        var license = Existing(Path.Combine(root, "LICENSE"), "LICENSE");

        var top = Path.Combine(outDir, "distro", $"{name}-{version}");
        output.WriteLine("== distro build (" + string.Join(", ", manifest.DistroProperties.Select(p => $"{p.Key}={p.Value}")) + ")");
        output.WriteLine(publisher.Publish(rid, Path.Combine(top, "lib"), version, distro: true));

        // Name, Comment, Categories and Keywords come from the metainfo (P8 Q3); the committed desktop file has the rest.
        var info = Metainfo.Parse(File.ReadAllText(metainfo));
        Write(Path.Combine(top, "share", "applications", id + ".desktop"), info.Desktop(File.ReadAllText(desktop), app.Name));
        var date = DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        Write(Path.Combine(top, "share", "metainfo", id + ".metainfo.xml"),
            File.ReadAllText(metainfo).Replace("<!-- @RELEASES@ -->", $"<release version=\"{version}\" date=\"{date}\" />", StringComparison.Ordinal));
        Copy(Icon(app.Png, "png"), Path.Combine(top, "share", "icons", "hicolor", "512x512", "apps", id + ".png"));
        // The app's own file types (shared-mime-info), when it has any.
        var mime = Path.Combine(root, "packaging", "linux", id + ".mime.xml");
        if (File.Exists(mime))
        {
            Copy(mime, Path.Combine(top, "share", "mime", "packages", id + ".xml"));
        }
        Copy(license, Path.Combine(top, "share", "licenses", name, "LICENSE"));
        var notices = Path.Combine(root, "THIRD-PARTY-NOTICES.md");
        if (File.Exists(notices))
        {
            Copy(notices, Path.Combine(top, "share", "licenses", name, "THIRD-PARTY-NOTICES.md"));
        }
        // Licences that the publish brings along (e.g. a bundled library's COPYING file) belong there too.
        foreach (var file in Directory.EnumerateFiles(Path.Combine(top, "lib")).Where(IsLicense))
        {
            var target = Path.Combine(top, "share", "licenses", name, Path.GetFileName(file));
            if (!File.Exists(target))
            {
                Copy(file, target);
            }
        }

        var tarball = Path.Combine(releases, $"{name}-{version}-linux-{arch}.tar.gz");
        using (var file = File.Create(tarball))
        using (var gzip = new GZipStream(file, CompressionLevel.Optimal))
        {
            TarFile.CreateFromDirectory(top, gzip, includeBaseDirectory: true);
        }
        return top;
    }

    /// <summary>
    /// <c>.deb</c> and <c>.rpm</c> from the distro folder through <c>packaging/linux/nfpm.yaml</c>, which reads
    /// <c>NFPM_ARCH</c> and <c>VERSION</c> and takes its content paths relative to the distro folder. Its
    /// <c>@SUMMARY@</c>, <c>@DESCRIPTION@</c> and <c>@TAGS@</c> come from the metainfo (a filled copy is used).
    /// </summary>
    private void Nfpm(string appId, string arch, SemVer version, string top, string outDir, string releases)
    {
        var template = Path.Combine(root, "packaging", "linux", "nfpm.yaml");
        if (!File.Exists(template))
        {
            return;
        }
        var config = Path.Combine(outDir, "nfpm.yaml");
        var tokens = Metainfo.Load(root, appId)?.Tokens("nfpm.yaml") ?? new Dictionary<string, string>();
        Write(config, TokenText.Fill(File.ReadAllText(template), tokens));
        var nfpmArch = arch == "x64" ? "amd64" : arch;
        var nfpm = runner.Find("nfpm");
        var engine = nfpm is null ? runner.Find("podman") ?? runner.Find("docker") : null;
        if (nfpm is null && engine is null)
        {
            const string Missing = "no nfpm, podman or docker for the .deb and .rpm";
            if (_env("CI") == "true")
            {
                throw new CommandException(Missing + ".");
            }
            output.WriteLine($"warning: skipped .deb and .rpm: {Missing} (CI fails on this).");
            return;
        }
        foreach (var format in new[] { "deb", "rpm" })
        {
            ProcessSpec spec = nfpm is not null
                ? new(nfpm, ["package", "--packager", format, "--target", releases + Path.DirectorySeparatorChar, "--config", config], top,
                    new Dictionary<string, string> { ["NFPM_ARCH"] = nfpmArch, ["VERSION"] = version.ToString() })
                : new(engine!,
                [
                    "run", "--rm", "-v", $"{outDir}:{outDir}:z", "-w", top,
                    "-e", $"NFPM_ARCH={nfpmArch}", "-e", $"VERSION={version}",
                    NfpmImage, "package", "--packager", format, "--target", releases + "/", "--config", config,
                ], root);
            var exit = runner.Run(spec);
            if (exit != 0)
            {
                throw new CommandException($"the .{format} failed (exit code {exit}).");
            }
        }
    }

    /// <summary>A <c>.dmg</c> with the portable zip's (signed) bundle and an Applications link to drag it to.</summary>
    private void Dmg(AppInfo app, string packId, string channel, string rid, SemVer version, string outDir, string releases)
    {
        var zip = Existing(Path.Combine(releases, $"{packId}-{channel}-Portable.zip"), "vpk's portable zip");
        var staging = Path.Combine(outDir, "dmg");
        Directory.CreateDirectory(staging);
        Run("ditto", ["-x", "-k", zip, staging]);
        Run("ln", ["-s", "/Applications", Path.Combine(staging, "Applications")]);
        // Named by packId like vpk's installers, so every download of a release shares one name (CheeseFM: LocalFM).
        var dmg = Path.Combine(releases, $"{packId}-{version}-{rid}.dmg");
        Run("hdiutil", ["create", "-volname", app.Name, "-srcfolder", staging, "-ov", "-format", "UDZO", dmg]);
        if (_env("VPK_SIGN_APP_IDENTITY") is { Length: > 0 } identity)
        {
            Run("codesign", ["--sign", identity, "--timestamp", dmg]);
        }
        if (_env("VPK_NOTARY_PROFILE") is { Length: > 0 } profile)
        {
            Run("xcrun", ["notarytool", "submit", dmg, "--keychain-profile", profile, "--wait"]);
            Run("xcrun", ["stapler", "staple", dmg]);
        }
    }

    // The default folder is emptied; a given one must be new or empty, so nothing stale is shipped.
    private string Prepare(string? given, string rid)
    {
        if (given is null)
        {
            var folder = Path.Combine(root, "artifacts", "package", rid);
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
            return folder;
        }
        var full = Path.GetFullPath(given, root);
        if (Directory.Exists(full) && Directory.EnumerateFileSystemEntries(full).Any())
        {
            throw new CommandException($"{full} is not empty; give a new or empty folder.");
        }
        return full;
    }

    private void Run(string program, IReadOnlyList<string> args)
    {
        var exit = runner.Run(new(program, args, root));
        if (exit != 0)
        {
            throw new CommandException($"{program} {string.Join(' ', args.Take(2))} failed (exit code {exit}).");
        }
    }

    private static string Icon(string? path, string kind) =>
        path is not null && File.Exists(path)
            ? path
            : throw new CommandException($"no .{kind} icon from CheeseSolutions.Sdk (set CheeseAppIcon in the app project; the build renders it).");

    private string Existing(string path, string what)
    {
        var full = Path.GetFullPath(path, root);
        return File.Exists(full) ? full : throw new CommandException($"{what} is missing: {Path.GetRelativePath(root, full)}.");
    }

    private string ExistingFolder(string path)
    {
        var full = Path.GetFullPath(path, root);
        return Directory.Exists(full) ? full : throw new CommandException($"--previous {path} is not a folder.");
    }

    private static bool IsLicense(string path)
    {
        var file = Path.GetFileName(path);
        return file.Contains("COPYING", StringComparison.OrdinalIgnoreCase)
            || file.StartsWith("LICENSE", StringComparison.OrdinalIgnoreCase)
            || file.StartsWith("LICENCE", StringComparison.OrdinalIgnoreCase);
    }

    private static void Copy(string from, string to)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(to)!);
        File.Copy(from, to, overwrite: true);
    }

    private static void Write(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private static void CopyTree(string from, string to)
    {
        foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
        {
            Copy(file, Path.Combine(to, Path.GetRelativePath(from, file)));
        }
    }
}
