using System.Globalization;

namespace CheeseSolutions.Build.Publish;

/// <summary>
/// The size of a publish folder against its budget in cheese.json (<c>sizeBudgetMB</c>, R8). Sizes are the sum of the
/// files' lengths in MB of 10^6 bytes, the same on every OS and file system.
/// </summary>
internal sealed record SizeBudget(string Rid, long Bytes, double? BudgetMB)
{
    public double MB => Bytes / 1e6;

    public bool Over => BudgetMB is { } budget && MB > budget;

    public static SizeBudget Measure(string folder, string rid, CheeseJson manifest) =>
        new(rid, new DirectoryInfo(folder).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length),
            manifest.SizeBudgetMB.TryGetValue(rid, out var mb) ? mb : null);

    public override string ToString() => BudgetMB is { } budget
        ? string.Create(CultureInfo.InvariantCulture, $"{Rid}: {MB:F1} MB of {budget:0.#} MB{(Over ? $" (over by {MB - budget:F1} MB)" : "")}")
        : string.Create(CultureInfo.InvariantCulture, $"{Rid}: {MB:F1} MB (no budget yet: add \"{Rid}\" to sizeBudgetMB in cheese.json once measured)");
}
