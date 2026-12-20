using System.Text.Json.Nodes;
using System.Xml.Linq;
using CheeseSolutions.Build.Readme;
using CheeseSolutions.Build.Sync;

namespace CheeseSolutions.Build.Doctor;

/// <summary>
/// The checks, each tied to a row of CheeseHub docs/standards/requirements.md. Only what can be read from the files
/// is checked; the rest of the standards still needs a human (or the assess-app skill).
/// </summary>
internal static partial class Checks
{
    public const string SdkName = "CheeseSolutions.Sdk";
    public const string TfmPrefix = "net11.0";
    public const string SdkMajor = "11";
    public const string TestRunner = "Microsoft.Testing.Platform";
    public const string ToolPackage = "cheesesolutions.build";

    private static readonly string[] BuildFiles = ["Directory.Build.props", "Directory.Build.targets"];

    /// <summary>Test packages the suite framework (xUnit v3 on MTP) replaces.</summary>
    private static readonly string[] OldTestPackages = ["xunit", "xunit.runner.visualstudio", "Microsoft.NET.Test.Sdk", "coverlet.collector"];

    private static readonly Lazy<HashSet<string>> SdkProperties = new(() =>
        XDocument.Parse(Templates.Read("sdk/Sdk.props")).Descendants("PropertyGroup").Elements()
            .Select(e => e.Name.LocalName).ToHashSet(StringComparer.Ordinal));

    /// <summary>The app's name, from CheeseAppName in Directory.Build.props (the SDK needs it too).</summary>
    public static string? AppName(Repo repo) =>
        Properties(repo.Xml("Directory.Build.props"), "CheeseAppName").Select(e => e.Value.Trim()).FirstOrDefault(v => v.Length > 0);

    /// <summary>The app id the SDK generates: CheeseAppId in Directory.Build.props, else io.github.CheeseSolutions.&lt;CheeseAppName&gt;.</summary>
    public static string? AppId(Repo repo) =>
        Properties(repo.Xml("Directory.Build.props"), "CheeseAppId").Select(e => e.Value.Trim()).FirstOrDefault(v => v.Length > 0)
        ?? (AppName(repo) is { } name ? "io.github.CheeseSolutions." + name : null);

    public static IEnumerable<Finding> All(Repo repo) =>
        Sdk(repo)
            .Concat(Overrides(repo))
            .Concat(Tests(repo))
            .Concat(TestSuites.Check(repo))
            .Concat(StartupHooks(repo))
            .Concat(Files(repo))
            .Concat(Layout(repo))
            .Concat(Metadata(repo))
            .Concat(Lockstep(repo));

    private static IEnumerable<Finding> Sdk(Repo repo)
    {
        var global = repo.Json("global.json");
        var version = Text(global?["sdk"]?["version"]);
        if (version is null || !version.StartsWith(SdkMajor + ".", StringComparison.Ordinal))
        {
            yield return new("sdk-version", "R4", $"global.json pins the .NET SDK {version ?? "(nothing)"}; the suite builds on {SdkMajor}.0.x.");
        }
        if (global?["msbuild-sdks"]?[SdkName] is null)
        {
            yield return new("sdk-pin", "R6", $"global.json does not pin {SdkName} in \"msbuild-sdks\".");
        }
        if (!ImportsSdk(repo.Xml("Directory.Build.props"), "Sdk.props") || !ImportsSdk(repo.Xml("Directory.Build.targets"), "Sdk.targets"))
        {
            yield return new("sdk-import", "R6", $"Directory.Build.props and Directory.Build.targets must import Sdk.props and Sdk.targets from {SdkName}.");
        }
        if (!ImportsSdk(repo.Xml("Directory.Packages.props"), "CheeseSolutions.Packages.props"))
        {
            yield return new("package-baseline", "R6", $"Directory.Packages.props does not import the package baseline (CheeseSolutions.Packages.props from {SdkName}).");
        }
        if (AppName(repo) is null)
        {
            yield return new("app-name", "R18", "Directory.Build.props does not set CheeseAppName (the SDK derives the product, copyright and repository URL from it).");
        }
        else if (AppId(repo) is { } id && CheeseJson.Load(repo).Manifest?.AppId is { } listed && listed != id)
        {
            yield return new("app-id", "R18", $"cheese.json's app.id {listed} differs from the SDK's CheeseAppId {id} (set CheeseAppId in Directory.Build.props, or fix cheese.json).");
        }
        foreach (var project in repo.Projects())
        {
            foreach (var tfm in Properties(repo.Xml(project), "TargetFramework", "TargetFrameworks")
                         .SelectMany(e => e.Value.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)))
            {
                if (tfm != TfmPrefix && !tfm.StartsWith(TfmPrefix + "-", StringComparison.Ordinal))
                {
                    yield return new("tfm", "R4", $"{project} targets {tfm}; the suite targets {TfmPrefix} (a platform TFM such as {TfmPrefix}-android is fine).");
                }
            }
        }
    }

    /// <summary>Settings the SDK makes that the repo sets again, and package versions it moves off the baseline.</summary>
    private static IEnumerable<Finding> Overrides(Repo repo)
    {
        var where = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
        foreach (var file in BuildFiles.Concat(repo.Projects()))
        {
            foreach (var property in Properties(repo.Xml(file)))
            {
                var name = property.Name.LocalName;
                // A platform TFM (net11.0-android) is a project's own choice, not an override.
                var platformTfm = name == "TargetFramework" && property.Value.StartsWith(TfmPrefix + "-", StringComparison.Ordinal);
                if (SdkProperties.Value.Contains(name) && !platformTfm)
                {
                    if (!where.TryGetValue(name, out var files))
                    {
                        where[name] = files = new SortedSet<string>(StringComparer.Ordinal);
                    }
                    files.Add(file);
                }
            }
        }
        foreach (var (name, files) in where)
        {
            yield return new($"sdk-override:{name}", "R24", $"{string.Join(", ", files)} set{(files.Count == 1 ? "s" : "")} {name}, which {SdkName} sets.");
        }
        var packages = repo.Xml("Directory.Packages.props");
        foreach (var update in packages?.Descendants("PackageVersion").Where(e => e.Attribute("Update") is not null) ?? [])
        {
            yield return new($"package-override:{update.Attribute("Update")!.Value}", "R6",
                $"Directory.Packages.props moves {update.Attribute("Update")!.Value} off the suite baseline to {update.Attribute("Version")?.Value}.");
        }
    }

    private static IEnumerable<Finding> Tests(Repo repo)
    {
        var tests = repo.Projects().Where(p => p.StartsWith("tests/", StringComparison.Ordinal)).ToList();
        if (tests.Count == 0)
        {
            yield return new("tests", "R14", "No test projects under tests/.");
        }
        if (Text(repo.Json("global.json")?["test"]?["runner"]) != TestRunner)
        {
            yield return new("test-runner", "R15", $"global.json does not select the {TestRunner} test runner (\"test\": {{ \"runner\": \"{TestRunner}\" }}).");
        }
        foreach (var project in tests)
        {
            var old = repo.Xml(project)?.Descendants("PackageReference")
                .Select(e => e.Attribute("Include")?.Value)
                .Where(id => id is not null && OldTestPackages.Contains(id, StringComparer.OrdinalIgnoreCase))
                .ToList() ?? [];
            if (old.Count > 0)
            {
                yield return new("test-framework", "R15", $"{project} references {string.Join(", ", old)}; the suite uses xunit.v3 on {TestRunner}.");
            }
        }
    }

    /// <summary>
    /// An app that ships Velopack's updater runs its startup hooks first in Main. <c>vpk pack</c> scans a JIT main assembly
    /// for <c>VelopackApp.Build()</c> and fails without it, so there the call must be in the app itself; an AOT app may use
    /// <c>CheeseUpdates.RunStartupHooks()</c> (docs/standards/updater.md).
    /// </summary>
    private static IEnumerable<Finding> StartupHooks(Repo repo)
    {
        if (CheeseJson.Load(repo).Manifest?.AppProject?.Replace('\\', '/').TrimEnd('/') is not { } app)
        {
            yield break;
        }
        var project = app.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) ? app : repo.FilesIn(app, "*.csproj").FirstOrDefault();
        if (project is null || !project.Contains('/', StringComparison.Ordinal) || repo.Xml(project) is not { } xml
            || !xml.Descendants("PackageReference").Any(e => e.Attribute("Include")?.Value is "CheeseSolutions.Updater.Velopack" or "Velopack"))
        {
            yield break;
        }
        // A conditional PublishAot still leaves JIT builds, so only an unconditional one counts; the project wins.
        var aot = Properties(xml, "PublishAot").Concat(Properties(repo.Xml("Directory.Build.props"), "PublishAot"))
            .FirstOrDefault(e => e.Attribute("Condition") is null && e.Parent?.Attribute("Condition") is null)
            ?.Value.Trim().Equals("true", StringComparison.OrdinalIgnoreCase) == true;
        var code = string.Join('\n', repo.SourcesUnder(project[..project.LastIndexOf('/')])
            .SelectMany(f => repo.Read(f)!.Split('\n')).Where(l => !l.TrimStart().StartsWith("//", StringComparison.Ordinal)));
        if (VelopackCall().IsMatch(code) || (aot && code.Contains("CheeseUpdates.RunStartupHooks(", StringComparison.Ordinal)))
        {
            yield break;
        }
        yield return new("startup-hooks", "R10", aot
            ? $"{project} never runs Velopack's startup hooks: call CheeseUpdates.RunStartupHooks() first in Main (docs/standards/updater.md)."
            : $"{project} is not Native AOT and never calls VelopackApp.Build(): vpk pack refuses it. Call "
                + "VelopackApp.Build().SetAutoApplyOnStartup(false).Run() first in Main, not CheeseUpdates.RunStartupHooks() (docs/standards/updater.md).");
    }

    [System.Text.RegularExpressions.GeneratedRegex(@"\bVelopackApp\s*\.\s*Build\s*\(")]
    private static partial System.Text.RegularExpressions.Regex VelopackCall();

    private static IEnumerable<Finding> Files(Repo repo)
    {
        var app = AppName(repo);
        foreach (var file in SyncedFiles.For(app, HubVersion(repo)))
        {
            var text = repo.Read(file.Path);
            if (text is null)
            {
                yield return new(file.Id, file.Requirement, $"{file.Path} is missing; run cheese sync.");
            }
            else if (file.Expected is not null && text != file.Expected)
            {
                yield return new(file.Id, file.Requirement, $"{file.Path} differs from CheeseHub templates/{file.Path}"
                    + (SyncedFiles.Managed.Contains(file.Path) ? "" : $" with {{{{App}}}} = {app}")
                    + "; run cheese sync (a deliberate change goes into the hub's copy, or becomes an exception).");
            }
        }
        if (repo.Read("CLAUDE.md") is { } claude && !claude.Split('\n').Any(l => l.Trim() == SyncedFiles.ClaudeImport))
        {
            yield return new("claude-suite-import", "R32", $"CLAUDE.md does not import the suite's AI rules: add the line {SyncedFiles.ClaudeImport} near its top (ADR 0025).");
        }
        if (repo.Read(".github/workflows/ci.yml") is { } ci && CiLabelEvents().IsMatch(ci))
        {
            yield return new("ci-label-events", "R24", ".github/workflows/ci.yml runs on labeled/unlabeled: a skipped run for any other "
                + "label hides the required checks and blocks the merge. Drop them (and the label `if`); the managed "
                + "changelog-label.yml reruns ci when no-changelog changes (docs/standards/ci.md).");
        }
        var license = repo.Read("LICENSE");
        if (license is null || !license.Contains("GNU GENERAL PUBLIC LICENSE", StringComparison.Ordinal) || !license.Contains("Version 3", StringComparison.Ordinal))
        {
            yield return new("license", "R3", "LICENSE is missing or is not the GPL v3 text.");
        }
        if (!repo.Projects().Append("Directory.Build.props").Any(p => Properties(repo.Xml(p), "CheeseAppIcon").Any()))
        {
            yield return new("app-icon", "R17", "No project sets CheeseAppIcon (the SDK renders the app icons from the master SVG).");
        }
    }

    /// <summary>
    /// The packaging metadata lives once, in the AppStream metainfo (R31, P8 Q3): its summary, description, categories
    /// and keywords; the desktop file, nfpm, winget and the PKGBUILD take them from it through <c>cheese package</c>
    /// and <c>cheese manifests</c>, so a hand-written copy (which drifts) is a finding.
    /// </summary>
    private static IEnumerable<Finding> Metadata(Repo repo)
    {
        if (AppId(repo) is not { } id || !repo.DirectoryExists("packaging/linux"))
        {
            yield break;
        }
        var path = Package.Metainfo.RelativePath(id);
        if (repo.Read(path) is not { } xml)
        {
            yield return new("metadata", "R31", $"{path} is missing: the packaging metadata (summary, description, categories, keywords) lives there.");
            yield break;
        }
        var (info, error) = ParseMetainfo(xml);
        if (info is null)
        {
            yield return new("metadata", "R31", $"{path}: {error}");
            yield break;
        }
        if (info.Gaps().ToList() is { Count: > 0 } gaps)
        {
            yield return new("metadata", "R31", $"{path} has no {string.Join(", ", gaps)}.");
        }

        var copies = new List<string>();
        if (repo.Read($"packaging/linux/{id}.desktop") is { } desktop)
        {
            var keys = desktop.Split('\n').Select(l => l.Split('=', 2)[0].Trim()).Where(k => Package.Metainfo.DesktopKeys.Contains(k)).ToList();
            if (keys.Count > 0)
            {
                copies.Add($"packaging/linux/{id}.desktop sets {string.Join(", ", keys)} (cheese package writes them)");
            }
        }
        void Expect(string file, string key, string token)
        {
            if (repo.Read(file) is { } text && text.Split('\n').FirstOrDefault(l => l.TrimStart().StartsWith(key, StringComparison.Ordinal)) is { } line
                && !line.Contains(token, StringComparison.Ordinal))
            {
                copies.Add($"{file}: {key.TrimEnd(':', '=')} is not {token}");
            }
        }
        foreach (var locale in repo.FilesIn("packaging/winget", "*.locale.*.yaml.in"))
        {
            Expect(locale, "ShortDescription:", "@SUMMARY@");
            Expect(locale, "Description:", "@DESCRIPTION@");
            Expect(locale, "Tags:", "@TAGS@");
        }
        Expect("packaging/aur/PKGBUILD.in", "pkgdesc=", "@SUMMARY@");
        if (repo.Read("packaging/linux/nfpm.yaml") is { } nfpm && !nfpm.Contains("@SUMMARY@", StringComparison.Ordinal))
        {
            copies.Add("packaging/linux/nfpm.yaml: the description does not use @SUMMARY@");
        }
        // Removed from cheese.json in P8: the field is ignored now, so report a leftover.
        if (repo.Read("cheese.json") is { } json && JsonObjectOrNull(json)?["app"]?["categories"] is not null)
        {
            copies.Add("cheese.json app.categories (the metainfo's first category is used)");
        }
        foreach (var copy in copies)
        {
            yield return new("metadata-copy", "R31", $"{copy}; the metainfo is the one source.");
        }
    }

    private static (Package.Metainfo? Info, string? Error) ParseMetainfo(string xml)
    {
        try
        {
            return (Package.Metainfo.Parse(xml), null);
        }
        catch (CommandException e)
        {
            return (null, e.Message);
        }
    }

    private static IEnumerable<Finding> Layout(Repo repo)
    {
        if (repo.Read("README.md") is not { } readme)
        {
            yield return new("readme", "R23", "README.md is missing.");
        }
        else
        {
            foreach (var finding in Readme(repo, readme))
            {
                yield return finding;
            }
        }
        if (!repo.Exists("CLAUDE.md"))
        {
            yield return new("ai-docs", "R20", "CLAUDE.md is missing (permanent guidance for AI sessions).");
        }
        if (!repo.DirectoryExists("changes"))
        {
            yield return new("changelog", "R26", "No changes/ folder for changelog fragments.");
        }
        if (!repo.DirectoryExists("src") || !repo.RootFiles("*.slnx").Any())
        {
            yield return new("layout", "R25", "Expected projects under src/ and a .slnx solution in the root.");
        }
        var scripts = repo.RootFiles("*.sh").Concat(repo.RootFiles("*.ps1")).ToList();
        if (scripts.Count > 0)
        {
            yield return new("layout-root-scripts", "R25", $"Scripts in the root ({string.Join(", ", scripts)}) belong in tools/.");
        }
        var tools = repo.Json("dotnet-tools.json") ?? repo.Json(".config/dotnet-tools.json");
        if (tools?["tools"] is not JsonObject pinned || !pinned.Any(t => string.Equals(t.Key, ToolPackage, StringComparison.OrdinalIgnoreCase)))
        {
            yield return new("cheese-tool", "R11", $"dotnet-tools.json does not pin {ToolPackage} (the cheese tool).");
        }
    }

    /// <summary>
    /// The hub pins move together (ADR 0014, ADR 0023): the SDK in global.json, the cheese tool and every reusable hub
    /// workflow ref name one version. A mix means a bump PR landed half (e.g. before nuget.org listed the packages).
    /// </summary>
    private static IEnumerable<Finding> Lockstep(Repo repo)
    {
        var pins = HubPins(repo);
        var versions = pins.Select(p => p.Version).Distinct(StringComparer.Ordinal).ToList();
        if (versions.Count > 1)
        {
            var list = string.Join(", ", pins.GroupBy(p => p.Version, StringComparer.Ordinal).Select(g => $"{g.Key} ({string.Join(", ", g.Select(p => p.Where).Distinct(StringComparer.Ordinal))})"));
            yield return new("hub-lockstep", "R11", $"The hub pins differ: {list}. The SDK, the cheese tool and the hub workflow refs move together in one bump.");
        }
    }

    /// <summary>The repo's hub version: its cheese tool pin, else the SDK pin, else this tool's own version.</summary>
    public static string HubVersion(Repo repo)
    {
        var pins = HubPins(repo);
        return pins.FirstOrDefault(p => p.Where.StartsWith("dotnet-tools.json", StringComparison.Ordinal)).Version
            ?? pins.FirstOrDefault(p => p.Where.StartsWith("global.json", StringComparison.Ordinal)).Version
            ?? (System.Reflection.CustomAttributeExtensions.GetCustomAttribute<System.Reflection.AssemblyInformationalVersionAttribute>(typeof(Checks).Assembly)?.InformationalVersion ?? "0.0.0").Split('+')[0];
    }

    /// <summary>Every hub pin in the repo: (where, version) for the SDK, the cheese tool and each hub workflow ref.</summary>
    public static IReadOnlyList<(string Where, string Version)> HubPins(Repo repo)
    {
        var pins = new List<(string Where, string Version)>();
        if (Text(repo.Json("global.json")?["msbuild-sdks"]?[SdkName]) is { } sdk)
        {
            pins.Add(("global.json " + SdkName, sdk));
        }
        var tools = repo.Json("dotnet-tools.json") ?? repo.Json(".config/dotnet-tools.json");
        if (tools?["tools"] is JsonObject pinned
            && pinned.FirstOrDefault(t => string.Equals(t.Key, ToolPackage, StringComparison.OrdinalIgnoreCase)).Value is { } tool
            && Text(tool["version"]) is { } toolVersion)
        {
            pins.Add(("dotnet-tools.json " + ToolPackage, toolVersion));
        }
        foreach (var file in repo.FilesIn(".github/workflows", "*.yml").Concat(repo.FilesIn(".github/workflows", "*.yaml")))
        {
            foreach (System.Text.RegularExpressions.Match m in HubWorkflowRef().Matches(repo.Read(file) ?? ""))
            {
                pins.Add((file, m.Groups[1].Value));
            }
        }
        return pins;
    }

    [System.Text.RegularExpressions.GeneratedRegex(@"^\s*types:\s*\[[^\]]*\b(un)?labeled\b", System.Text.RegularExpressions.RegexOptions.Multiline)]
    private static partial System.Text.RegularExpressions.Regex CiLabelEvents();

    [System.Text.RegularExpressions.GeneratedRegex(@"CheeseSolutions/CheeseHub/\.github/workflows/[^@\s]+@v([0-9][^\s""']*)")]
    private static partial System.Text.RegularExpressions.Regex HubWorkflowRef();

    /// <summary>The standard headings, and the generated blocks against what cheese readme would write.</summary>
    private static IEnumerable<Finding> Readme(Repo repo, string readme)
    {
        if (ReadmeBlocks.SectionProblems(readme) is { Count: > 0 } sections)
        {
            yield return new("readme-sections", "R23", $"README.md lacks the standard heading(s) {string.Join(", ", sections)} (docs/standards/readme.md).");
        }
        if (MissingImages(repo, readme) is { Count: > 0 } images)
        {
            yield return new("readme-image", "R23", $"README.md shows {string.Join(", ", images)}, which {(images.Count == 1 ? "is" : "are")} not in the repo (GitHub, the org profile and the download site show a broken image).");
        }
        var (manifest, _) = CheeseJson.Load(repo);
        var (inputs, _) = manifest is null ? (null, null) : ReadmeInputs.For(repo, manifest);
        if (inputs is null)
        {
            yield break; // cheese-json or the app name is reported on its own
        }
        var (_, changed, missing) = ReadmeBlocks.Render(readme, inputs);
        foreach (var name in ReadmeBlocks.Names)
        {
            if (missing.Contains(name))
            {
                yield return new($"readme-block:{name}", "R23", $"README.md has no <!-- cheese:{name} --> block (docs/standards/readme.md).");
            }
            else if (changed.Contains(name))
            {
                yield return new($"readme-block:{name}", "R23", $"README.md's {name} block is out of date; run cheese readme.");
            }
        }
    }

    /// <summary>The README's repo-relative images (HTML or Markdown) that do not exist; URLs are not checked.</summary>
    internal static List<string> MissingImages(Repo repo, string readme) =>
        [.. ReadmeImage().Matches(readme)
            .Select(m => (m.Groups[1].Success ? m.Groups[1] : m.Groups[2]).Value)
            .Where(src => !src.Contains(':', StringComparison.Ordinal) && !src.StartsWith('#') && !src.StartsWith('/'))
            .Select(src => src.Split('?', '#')[0])
            .Distinct(StringComparer.Ordinal)
            .Where(src => !repo.Exists(src.StartsWith("./", StringComparison.Ordinal) ? src[2..] : src))];

    [System.Text.RegularExpressions.GeneratedRegex("""<img[^>]*\ssrc="([^"]+)"|!\[[^\]]*\]\(\s*<?([^)\s>]+)""")]
    private static partial System.Text.RegularExpressions.Regex ReadmeImage();

    private static JsonNode? JsonObjectOrNull(string json)
    {
        try
        {
            return JsonNode.Parse(json);
        }
        catch (System.Text.Json.JsonException)
        {
            return null; // cheese-json reports it
        }
    }

    private static string? Text(JsonNode? node) => node is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    /// <summary>MSBuild properties (children of any PropertyGroup), optionally only those with the given names.</summary>
    private static IEnumerable<XElement> Properties(XDocument? project, params string[] names) =>
        project?.Descendants("PropertyGroup").Elements().Where(e => names.Length == 0 || names.Contains(e.Name.LocalName, StringComparer.Ordinal)) ?? [];

    private static bool ImportsSdk(XDocument? file, string project) =>
        file?.Descendants("Import").Any(e => e.Attribute("Project")?.Value == project && e.Attribute("Sdk")?.Value == SdkName) == true;
}
