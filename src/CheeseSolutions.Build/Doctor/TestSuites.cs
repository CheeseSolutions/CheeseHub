using System.Globalization;
using System.Text.RegularExpressions;

namespace CheeseSolutions.Build.Doctor;

/// <summary>The app's test projects against the <c>test-suites</c> list its ci.yml hands to app-ci.yml.</summary>
internal static partial class TestSuites
{
    private const string Ci = ".github/workflows/ci.yml";

    /// <summary>Below this many test methods a low floor is fine (a suite may hold a single test).</summary>
    private const int FewMethods = 10;

    public static IEnumerable<Finding> Check(Repo repo)
    {
        // Without a list, app-ci.yml runs `dotnet test` on everything, or the app's own test-command.
        if (repo.Read(Ci) is not { } ci || Parse(ci) is not { } suites)
        {
            yield break;
        }
        // Another workflow or the test-command may run a project by name (comments don't count).
        var workflows = string.Join('\n', repo.FilesIn(".github/workflows", "*.yml").Concat(repo.FilesIn(".github/workflows", "*.yaml"))
            .SelectMany(f => repo.Read(f)!.Split('\n')).Where(l => !l.TrimStart().StartsWith('#')));
        foreach (var project in repo.Projects().Where(p => p.StartsWith("tests/", StringComparison.Ordinal)))
        {
            var folder = project[..project.LastIndexOf('/')];
            var name = Path.GetFileNameWithoutExtension(project);
            if (!IsTestProject(repo, project, name))
            {
                continue;
            }
            var listed = suites.Where(s => "tests/" + s.Name == folder || "tests/" + s.Name == project).ToList();
            if (listed.Count == 0)
            {
                if (!Regex.IsMatch(workflows, $@"(?<![\w.-]){Regex.Escape(name)}(?![\w-]|\.\w)"))
                {
                    yield return new($"ci-tests:{name}", "R14", $"CI never runs {project}: add \"{name} <minimum test count>\" to test-suites in {Ci}.");
                }
                continue;
            }
            var floor = listed.Max(s => s.Minimum);
            var methods = repo.SourcesUnder(folder).Sum(f => TestAttribute().Count(repo.Read(f)!));
            if (methods >= FewMethods && floor * 2 < methods)
            {
                yield return new($"ci-test-floor:{name}", "R14", $"{Ci} accepts {name} with {floor} test(s), but it has {methods} test methods: "
                    + "raise the minimum to a little under the suite's count, or lost tests go unnoticed.");
            }
        }
    }

    /// <summary>The lines of the <c>test-suites: |</c> block (name, minimum), or null when ci.yml has none.</summary>
    internal static IReadOnlyList<(string Name, int Minimum)>? Parse(string ci)
    {
        var lines = ci.Split('\n');
        var start = Array.FindIndex(lines, l => SuitesKey().IsMatch(l));
        if (start < 0)
        {
            return null;
        }
        var indent = Indent(lines[start]);
        return [.. lines.Skip(start + 1)
            .TakeWhile(l => string.IsNullOrWhiteSpace(l) || Indent(l) > indent)
            .Select(l => l.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .Where(w => w.Length > 0)
            .Select(w => (w[0], w.Length > 1 && int.TryParse(w[1], NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : 0))];
    }

    private static int Indent(string line) => line.Length - line.TrimStart().Length;

    /// <summary>Named *.Tests, or uses xUnit itself; a shared helper project under tests/ is neither.</summary>
    private static bool IsTestProject(Repo repo, string project, string name) =>
        name.EndsWith(".Tests", StringComparison.Ordinal)
        || repo.Xml(project)?.Descendants("PackageReference").Any(e => e.Attribute("Include")?.Value.StartsWith("xunit.v3", StringComparison.OrdinalIgnoreCase) == true) == true;

    [GeneratedRegex(@"^\s*test-suites:\s*[|>][+-]?\s*(#.*)?$")]
    private static partial Regex SuitesKey();

    /// <summary>[Fact], [Theory] and their variants ([AvaloniaFact], [LinuxFact(…)]): a theory counts once, so this is a lower bound.</summary>
    [GeneratedRegex(@"^[ \t]*\[(?:[\w.]+(?:\([^\]\n]*\))?,\s*)*[\w.]*(?:Fact|Theory)(?:Attribute)?\s*[\](,]", RegexOptions.Multiline)]
    private static partial Regex TestAttribute();
}
