using System.Text;

namespace CheeseSolutions.Build.Doctor;

/// <summary>
/// What doctor found: warnings (not excepted), findings excepted in cheese.json with their reasons, and exceptions
/// that no longer match a finding (reported as warnings, so stale ones get removed).
/// </summary>
internal sealed class Report
{
    public required string App { get; init; }

    public required string Root { get; init; }

    public required IReadOnlyList<Finding> Warnings { get; init; }

    public required IReadOnlyList<(Finding Finding, string Reason)> Excepted { get; init; }

    public static Report For(Repo repo)
    {
        var findings = Checks.All(repo).ToList();
        var (manifest, problem) = CheeseJson.Load(repo);
        var exceptions = manifest?.Exceptions ?? new Dictionary<string, string>();
        var warnings = findings.Where(f => !exceptions.ContainsKey(f.Id)).ToList();
        if (problem is not null)
        {
            warnings.Insert(0, new("cheese-json", "R25", problem));
        }
        warnings.AddRange(exceptions.Keys.Where(id => findings.All(f => f.Id != id)).Order(StringComparer.Ordinal)
            .Select(id => new Finding($"unused-exception:{id}", "R25", $"cheese.json excepts \"{id}\", which doctor no longer finds; remove it.")));
        return new Report
        {
            App = Checks.AppName(repo) ?? Path.GetFileName(repo.Root),
            Root = repo.Root,
            Warnings = warnings,
            Excepted = [.. findings.Where(f => exceptions.ContainsKey(f.Id)).Select(f => (f, exceptions[f.Id]))],
        };
    }

    public string ToText()
    {
        var text = new StringBuilder();
        text.Append("cheese doctor: ").Append(App).Append(" (").Append(Root).AppendLine(")");
        foreach (var f in Warnings)
        {
            text.Append("  warning ").Append(f.Id).Append(" [").Append(f.Requirement).Append("]: ").AppendLine(f.Message);
        }
        foreach (var (f, reason) in Excepted)
        {
            text.Append("  excepted ").Append(f.Id).Append(" [").Append(f.Requirement).Append("]: ").AppendLine(reason);
        }
        text.Append(Summary()).AppendLine();
        return text.ToString();
    }

    public string ToMarkdown()
    {
        var md = new StringBuilder();
        md.Append("## cheese doctor: ").AppendLine(App).AppendLine();
        md.AppendLine(Summary()).AppendLine();
        if (Warnings.Count > 0)
        {
            md.AppendLine("| Check | Req. | Finding |").AppendLine("|---|---|---|");
            foreach (var f in Warnings)
            {
                md.Append("| `").Append(f.Id).Append("` | ").Append(f.Requirement).Append(" | ").Append(Cell(f.Message)).AppendLine(" |");
            }
            md.AppendLine();
        }
        if (Excepted.Count > 0)
        {
            md.AppendLine("Excepted in `cheese.json`:").AppendLine().AppendLine("| Check | Req. | Reason |").AppendLine("|---|---|---|");
            foreach (var (f, reason) in Excepted)
            {
                md.Append("| `").Append(f.Id).Append("` | ").Append(f.Requirement).Append(" | ").Append(Cell(reason)).AppendLine(" |");
            }
            md.AppendLine();
        }
        return md.ToString();
    }

    private string Summary() =>
        Warnings.Count == 0
            ? $"No warnings ({Excepted.Count} excepted)."
            : $"{Warnings.Count} warning{(Warnings.Count == 1 ? "" : "s")}, {Excepted.Count} excepted.";

    private static string Cell(string text) => text.Replace("|", "\\|", StringComparison.Ordinal);
}
