using System.Globalization;
using System.Security.Cryptography;
using CheeseSolutions.Build.Changes;
using CheeseSolutions.Build.Doctor;

namespace CheeseSolutions.Build.Package;

/// <summary>
/// <c>cheese manifests</c> (ADR 0014): fills every <c>packaging/**/*.in</c> template (Flatpak, AUR, winget, later
/// Homebrew) with the version and the checksums of the release files in a folder, into
/// <c>&lt;dir&gt;/manifests/&lt;path without .in&gt;</c>. Tokens:
/// <list type="bullet">
/// <item><c>@VERSION@</c>, <c>@DATE@</c> (UTC, yyyy-mm-dd).</item>
/// <item><c>@SUMMARY@</c>, <c>@DESCRIPTION@</c> (the paragraphs on one line), <c>@TAGS@</c> (a YAML list of the keywords):
/// the AppStream metainfo's (<see cref="Metainfo"/>), the one source of packaging metadata.</item>
/// <item><c>@SHA256_LINUX_X64@</c>, <c>@SHA256_LINUX_ARM64@</c>: the distro tarballs.</item>
/// <item><c>@SHA256_WIN_X64@</c>, <c>@SHA256_WIN_ARM64@</c>: the Setup.exe files, in upper case (winget's style).</item>
/// <item><c>@SHA256_OSX_ARM64@</c>, <c>@SHA256_OSX_X64@</c>: the .dmg files.</item>
/// </list>
/// A token left over (a file missing, or an unknown <c>@SHA256_…@</c>) is an error unless <c>--allow-missing</c>.
/// </summary>
internal sealed class ManifestsCommand(string root, TextWriter output, IProcessRunner runner, TimeProvider clock)
{
    /// <summary>The release file behind each checksum token.</summary>
    public static IReadOnlyDictionary<string, string> Files(string packId, string linuxName, SemVer version) => new Dictionary<string, string>
    {
        ["SHA256_LINUX_X64"] = $"{linuxName}-{version}-linux-x64.tar.gz",
        ["SHA256_LINUX_ARM64"] = $"{linuxName}-{version}-linux-arm64.tar.gz",
        ["SHA256_WIN_X64"] = $"{packId}-win-x64-Setup.exe",
        ["SHA256_WIN_ARM64"] = $"{packId}-win-arm64-Setup.exe",
        ["SHA256_OSX_ARM64"] = $"{packId}-{version}-osx-arm64.dmg",
        ["SHA256_OSX_X64"] = $"{packId}-{version}-osx-x64.dmg",
    };

    public void Fill(string versionText, string dirText, bool allowMissing)
    {
        var version = Options.Version(versionText);
        var dir = Path.GetFullPath(dirText, root);
        if (!Directory.Exists(dir))
        {
            throw new CommandException($"{dir} is not a folder.");
        }
        var packaging = Path.Combine(root, "packaging");
        var templates = Directory.Exists(packaging)
            ? Directory.EnumerateFiles(packaging, "*.in", SearchOption.AllDirectories).Order(StringComparer.Ordinal).ToList()
            : [];
        if (templates.Count == 0)
        {
            output.WriteLine("No packaging/**/*.in templates.");
            return;
        }

        var manifest = CheeseJson.LoadOrThrow(root);
        var app = AppInfo.Read(runner, root, new Publish.Publisher(runner, root, manifest).Project);
        var tokens = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["VERSION"] = version.ToString(),
            ["DATE"] = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        };
        var metainfo = manifest.AppId is { } appId ? Metainfo.Load(root, appId) : null;
        foreach (var (token, file) in Files(manifest.PackId ?? app.Name, manifest.LinuxName ?? app.Name.ToLowerInvariant(), version))
        {
            var path = Path.Combine(dir, file);
            if (File.Exists(path))
            {
                var hash = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
                tokens[token] = token.StartsWith("SHA256_WIN", StringComparison.Ordinal) ? hash.ToUpperInvariant() : hash;
            }
        }

        var missing = new List<string>();
        foreach (var template in templates)
        {
            var relative = Path.GetRelativePath(packaging, template)[..^3];
            var text = Templates.Normalize(File.ReadAllText(template));
            var own = metainfo is null ? tokens : new Dictionary<string, string>(tokens, StringComparer.Ordinal);
            if (metainfo is not null)
            {
                foreach (var (token, value) in metainfo.Tokens(Path.GetFileName(relative)))
                {
                    own[token] = value;
                }
            }
            var filled = TokenText.Fill(text, own);
            var left = TokenText.Left(filled);
            if (left.Count > 0)
            {
                missing.Add($"{relative.Replace('\\', '/')}: {string.Join(", ", left)}");
            }
            var target = Path.Combine(dir, "manifests", relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.WriteAllText(target, filled);
            output.WriteLine($"manifests/{relative.Replace('\\', '/')}");
        }
        if (missing.Count > 0)
        {
            var message = "tokens left (their release files are not in the folder, or the token is unknown):\n  " + string.Join("\n  ", missing);
            if (!allowMissing)
            {
                throw new CommandException(message);
            }
            output.WriteLine("warning: " + message);
        }
    }
}
