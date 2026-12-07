using System.Diagnostics;
using CheeseSolutions.Build.Changes;

namespace CheeseSolutions.Build.Publish;

/// <summary>
/// <c>cheese publish</c> (ADR 0014): <c>dotnet publish</c> of the app project (cheese.json <c>app.project</c>) for one
/// RID, then the size budget. Exit codes: 0 done, 1 a failed publish, an exceeded budget or a problem in the manifest,
/// 2 a usage error.
/// </summary>
internal sealed class PublishCommand(string root, TextWriter output, TextWriter error, Func<IReadOnlyList<string>, int>? dotnet = null)
{
    public const string Usage = """
               cheese publish -r <rid> [--version <x.y.z>] [-o <dir>] [--distro]
        """;

    public const string Help = """
        publish  dotnet publish of cheese.json's app.project for a RID (Release), into artifacts/publish/<rid>/ or -o
                 (which must be new or empty), then checks the folder against sizeBudgetMB. --distro adds
                 distroProperties (builds a package manager updates) and publishes to artifacts/publish/<rid>-distro/.
        """;

    private readonly Func<IReadOnlyList<string>, int>? _dotnetOverride = dotnet;

    public int Run(string[] args)
    {
        try
        {
            return Publish(args);
        }
        catch (CommandException e)
        {
            error.WriteLine($"cheese publish: {e.Message}");
            return 1;
        }
    }

    /// <summary>The <c>dotnet</c> arguments for a publish; the version and the distro properties become -p: options.</summary>
    public static IReadOnlyList<string> Arguments(CheeseJson manifest, string rid, string folder, SemVer? version, bool distro)
    {
        List<string> args = ["publish", manifest.AppProject!, "-c", "Release", "-r", rid, "-o", folder, "--nologo"];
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

    private int Publish(string[] args)
    {
        string? rid = null, versionText = null, folder = null;
        var distro = false;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "-r" or "--runtime" when i + 1 < args.Length && rid is null:
                    rid = args[++i];
                    break;
                case "--version" when i + 1 < args.Length && versionText is null:
                    versionText = args[++i];
                    break;
                case "-o" or "--output" when i + 1 < args.Length && folder is null:
                    folder = args[++i];
                    break;
                case "--distro" when !distro:
                    distro = true;
                    break;
                default:
                    error.WriteLine("usage:\n" + Usage);
                    return 2;
            }
        }
        if (rid is null)
        {
            error.WriteLine("usage:\n" + Usage);
            return 2;
        }

        var manifest = CheeseJson.LoadOrThrow(root);
        if (manifest.AppProject is null)
        {
            throw new CommandException("cheese.json has no \"app\": { \"project\": \"src/<App>\" } to publish.");
        }
        if (!manifest.Rids.Contains(rid))
        {
            throw new CommandException($"{rid} is not one of the app's RIDs ({string.Join(", ", manifest.Rids)}; cheese.json \"rids\").");
        }
        SemVer? version = null;
        if (versionText is not null)
        {
            version = SemVer.Parse(versionText.StartsWith('v') ? versionText[1..] : versionText)
                ?? throw new CommandException($"'{versionText}' is not a version like 1.2.3.");
        }

        // A publish folder with leftovers would be measured with them: the default one is emptied, a given one must be.
        if (folder is null)
        {
            folder = Path.Combine(root, "artifacts", "publish", distro ? rid + "-distro" : rid);
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
        else
        {
            folder = Path.GetFullPath(folder, root);
            if (Directory.Exists(folder) && Directory.EnumerateFileSystemEntries(folder).Any())
            {
                throw new CommandException($"{folder} is not empty; give a new or empty folder.");
            }
        }

        var arguments = Arguments(manifest, rid, folder, version, distro);
        var exit = _dotnetOverride is { } run ? run(arguments) : RunDotnet(arguments);
        if (exit != 0)
        {
            throw new CommandException($"dotnet publish failed (exit code {exit}).");
        }

        var size = SizeBudget.Measure(folder, rid, manifest);
        output.WriteLine(size);
        if (size.Over)
        {
            if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true")
            {
                output.WriteLine($"::error::{size}");
            }
            throw new CommandException($"the {rid} publish folder is over its size budget (cheese.json sizeBudgetMB).");
        }
        output.WriteLine($"output: {folder}");
        return 0;
    }

    // dotnet's own output goes straight to the console: a publish is long, and its errors are what the user needs.
    private int RunDotnet(IReadOnlyList<string> args)
    {
        var info = new ProcessStartInfo("dotnet") { UseShellExecute = false, WorkingDirectory = root };
        foreach (var arg in args)
        {
            info.ArgumentList.Add(arg);
        }
        output.Flush();
        using var process = Process.Start(info) ?? throw new CommandException("could not start dotnet.");
        process.WaitForExit();
        return process.ExitCode;
    }
}
