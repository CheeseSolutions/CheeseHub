using System.Text.Json.Nodes;
using System.Xml.Linq;

namespace CheeseSolutions.Build.Doctor;

/// <summary>
/// The checks, each tied to a row of CheeseHub docs/standards/requirements.md. Only what can be read from the files
/// is checked; the rest of the standards still needs a human (or the assess-app skill).
/// </summary>
internal static class Checks
{
    public const string SdkName = "CheeseSolutions.Sdk";
    public const string TfmPrefix = "net11.0";
    public const string SdkMajor = "11";
    public const string TestRunner = "Microsoft.Testing.Platform";
    public const string ToolPackage = "cheesesolutions.build";

    /// <summary>Files with a "managed by CheeseHub" marker: copied unchanged (cheese sync, later).</summary>
    public static readonly string[] ManagedFiles = [".editorconfig", ".gitattributes", ".github/workflows/dco.yml"];

    /// <summary>Copied from the hub's templates/ with {{App}} replaced by the app's name.</summary>
    public static readonly string[] CommunityFiles = ["CONTRIBUTING.md", "SECURITY.md", "CODE_OF_CONDUCT.md"];

    private static readonly string[] BuildFiles = ["Directory.Build.props", "Directory.Build.targets"];

    /// <summary>Test packages the suite framework (xUnit v3 on MTP) replaces.</summary>
    private static readonly string[] OldTestPackages = ["xunit", "xunit.runner.visualstudio", "Microsoft.NET.Test.Sdk", "coverlet.collector"];

    private static readonly Lazy<HashSet<string>> SdkProperties = new(() =>
        XDocument.Parse(Templates.Read("sdk/Sdk.props")).Descendants("PropertyGroup").Elements()
            .Select(e => e.Name.LocalName).ToHashSet(StringComparer.Ordinal));

    /// <summary>The app's name, from CheeseAppName in Directory.Build.props (the SDK needs it too).</summary>
    public static string? AppName(Repo repo) =>
        Properties(repo.Xml("Directory.Build.props"), "CheeseAppName").Select(e => e.Value.Trim()).FirstOrDefault(v => v.Length > 0);

    public static IEnumerable<Finding> All(Repo repo) =>
        Sdk(repo)
            .Concat(Overrides(repo))
            .Concat(Tests(repo))
            .Concat(Files(repo))
            .Concat(Layout(repo));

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

    private static IEnumerable<Finding> Files(Repo repo)
    {
        foreach (var file in ManagedFiles)
        {
            var text = repo.Read(file);
            if (text != Templates.Read("templates/" + file))
            {
                yield return new($"managed-file:{file}", "R24", text is null
                    ? $"{file} is missing; copy it from CheeseHub templates/{file}."
                    : $"{file} differs from CheeseHub templates/{file} (managed: change the hub's copy, then roll it out).");
            }
        }
        var app = AppName(repo);
        foreach (var file in CommunityFiles)
        {
            var text = repo.Read(file);
            if (text is null)
            {
                yield return new($"community-file:{file}", "R29", $"{file} is missing; copy it from CheeseHub templates/{file}.");
            }
            else if (app is not null && text != Templates.Read("templates/" + file).Replace("{{App}}", app, StringComparison.Ordinal))
            {
                yield return new($"community-file:{file}", "R29", $"{file} differs from CheeseHub templates/{file} with {{{{App}}}} = {app}.");
            }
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

    private static IEnumerable<Finding> Layout(Repo repo)
    {
        if (!repo.Exists("README.md"))
        {
            yield return new("readme", "R23", "README.md is missing.");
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
            yield return new("layout-root-scripts", "R25", $"Scripts in the root ({string.Join(", ", scripts)}) belong in tools/ until the cheese tool replaces them.");
        }
        var tools = repo.Json("dotnet-tools.json") ?? repo.Json(".config/dotnet-tools.json");
        if (tools?["tools"] is not JsonObject pinned || !pinned.Any(t => string.Equals(t.Key, ToolPackage, StringComparison.OrdinalIgnoreCase)))
        {
            yield return new("cheese-tool", "R11", $"dotnet-tools.json does not pin {ToolPackage} (the cheese tool).");
        }
    }

    private static string? Text(JsonNode? node) => node is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    /// <summary>MSBuild properties (children of any PropertyGroup), optionally only those with the given names.</summary>
    private static IEnumerable<XElement> Properties(XDocument? project, params string[] names) =>
        project?.Descendants("PropertyGroup").Elements().Where(e => names.Length == 0 || names.Contains(e.Name.LocalName, StringComparer.Ordinal)) ?? [];

    private static bool ImportsSdk(XDocument? file, string project) =>
        file?.Descendants("Import").Any(e => e.Attribute("Project")?.Value == project && e.Attribute("Sdk")?.Value == SdkName) == true;
}
