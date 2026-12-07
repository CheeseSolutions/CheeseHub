using System.Text.Json;

namespace CheeseSolutions.Build;

/// <summary>
/// The app's identity as MSBuild evaluates its project (ADR 0014): the name (<c>CheeseAppName</c>), the executable's
/// name, the authors, and the icons CheeseSolutions.Sdk renders from <c>CheeseAppIcon</c> (they exist after a build).
/// </summary>
internal sealed record AppInfo(string Name, string AssemblyName, string Authors, string? Ico, string? Icns, string? Png)
{
    private static readonly string[] Properties = ["CheeseAppName", "AssemblyName", "Authors", "CheeseAppIco", "CheeseAppIcns", "CheeseAppPng"];

    public static AppInfo Read(IProcessRunner runner, string root, string project)
    {
        var (exit, output) = runner.Capture(new("dotnet", ["msbuild", project, .. Properties.Select(p => "-getProperty:" + p)], root));
        if (exit != 0)
        {
            throw new CommandException($"dotnet msbuild could not evaluate {project} (exit code {exit}).");
        }
        Dictionary<string, string> values;
        try
        {
            values = JsonElement.Parse(output).GetProperty("Properties").EnumerateObject()
                .ToDictionary(p => p.Name, p => p.Value.GetString() ?? "", StringComparer.Ordinal);
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new CommandException($"dotnet msbuild printed no properties for {project}: {output.Trim()}");
        }
        string? Get(string name) => values.TryGetValue(name, out var v) && v.Length > 0 ? v : null;
        return new(
            Get("CheeseAppName") ?? throw new CommandException($"{project} has no CheeseAppName (set it in Directory.Build.props)."),
            Get("AssemblyName") ?? throw new CommandException($"{project} has no AssemblyName."),
            Get("Authors") ?? "CheeseSolutions contributors",
            Get("CheeseAppIco"), Get("CheeseAppIcns"), Get("CheeseAppPng"));
    }
}
