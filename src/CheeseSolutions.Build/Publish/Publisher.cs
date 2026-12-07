using CheeseSolutions.Build.Changes;

namespace CheeseSolutions.Build.Publish;

/// <summary>
/// <c>dotnet publish</c> of the app project for one RID, then its size against the budget (R8). Used by <c>publish</c>
/// and <c>package</c>.
/// </summary>
internal sealed class Publisher(IProcessRunner runner, string root, CheeseJson manifest)
{
    public string Project => manifest.AppProject ?? throw new CommandException("cheese.json has no \"app\": { \"project\": \"src/<App>\" } to publish.");

    /// <summary>The <c>dotnet</c> arguments: the version and, for a distro build, the distro properties become -p: options.</summary>
    public IReadOnlyList<string> Arguments(string rid, string folder, SemVer? version, bool distro)
    {
        List<string> args = ["publish", Project, "-c", "Release", "-r", rid, "-o", folder, "--nologo"];
        if (version is not null)
        {
            args.Add($"-p:Version={version}");
        }
        if (distro)
        {
            args.AddRange(manifest.DistroProperties.Select(p => $"-p:{p.Key}={p.Value}"));
        }
        return args;
    }

    /// <summary>Publishes into <paramref name="folder"/>, which must be new or empty, and measures it.</summary>
    public SizeBudget Publish(string rid, string folder, SemVer? version, bool distro)
    {
        if (!manifest.Rids.Contains(rid))
        {
            throw new CommandException($"{rid} is not one of the app's RIDs ({string.Join(", ", manifest.Rids)}; cheese.json \"rids\").");
        }
        if (Directory.Exists(folder) && Directory.EnumerateFileSystemEntries(folder).Any())
        {
            throw new CommandException($"{folder} is not empty; give a new or empty folder.");
        }
        var exit = runner.Run(new("dotnet", Arguments(rid, folder, version, distro), root));
        if (exit != 0)
        {
            throw new CommandException($"dotnet publish failed (exit code {exit}).");
        }
        return SizeBudget.Measure(folder, rid, manifest);
    }

    /// <summary>Reports the size; over the budget is an error (on GitHub Actions also an annotation).</summary>
    public static void Report(SizeBudget size, TextWriter output)
    {
        output.WriteLine(size);
        if (!size.Over)
        {
            return;
        }
        if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true")
        {
            output.WriteLine($"::error::{size}");
        }
        throw new CommandException($"the {size.Rid} publish folder is over its size budget (cheese.json sizeBudgetMB).");
    }
}
