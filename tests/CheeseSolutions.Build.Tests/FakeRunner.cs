namespace CheeseSolutions.Build.Tests;

/// <summary>
/// Stands in for dotnet, vpk, nfpm and the macOS tools: records every call and writes what the real program would
/// leave behind, so the commands can be tested for every OS on any OS.
/// </summary>
internal sealed class FakeRunner(string root) : IProcessRunner
{
    public List<ProcessSpec> Calls { get; } = [];

    /// <summary>Programs that <see cref="Find"/> finds.</summary>
    public HashSet<string> OnPath { get; } = [];

    /// <summary>The size of a publish folder.</summary>
    public long PublishBytes { get; set; } = 1_000;

    /// <summary>More files a publish leaves in its folder (e.g. a bundled library's licence).</summary>
    public List<string> PublishExtras { get; } = [];

    /// <summary>A call that fails: (program, first argument) → exit code.</summary>
    public (string Program, string Arg, int Exit)? Fail { get; set; }

    /// <summary>Answers a captured call (gh api …) instead of the default msbuild properties; null falls through.</summary>
    public Func<ProcessSpec, (int Exit, string Output)?>? OnCapture { get; set; }

    /// <summary>Handles a run call (and leaves its files behind) instead of the default; null falls through.</summary>
    public Func<ProcessSpec, int?>? OnRun { get; set; }

    public IEnumerable<string> Commands => Calls.Select(c => c.ToString());

    public int Run(ProcessSpec spec)
    {
        Calls.Add(spec);
        var args = spec.Args;
        if (Fail is var (program, arg, exit) && spec.File.EndsWith(program, StringComparison.Ordinal) && args.Count > 0 && args[0] == arg)
        {
            return exit;
        }
        if (OnRun?.Invoke(spec) is { } handled)
        {
            return handled;
        }
        switch (spec.File, args.Count > 0 ? args[0] : null)
        {
            case ("dotnet", "publish"):
                var folder = Value(args, "-o");
                Directory.CreateDirectory(folder);
                File.WriteAllBytes(Path.Combine(folder, "app"), new byte[PublishBytes]);
                foreach (var extra in PublishExtras)
                {
                    File.WriteAllText(Path.Combine(folder, extra), extra);
                }
                break;
            case ("dotnet", "vpk"):
                var output = Value(args, "--outputDir");
                var id = Value(args, "--packId");
                var channel = Value(args, "--channel");
                var version = Value(args, "--packVersion");
                Touch(output, $"{id}-{version}-{channel}-full.nupkg", $"releases.{channel}.json");
                Touch(output, Value(args, "--runtime") switch
                {
                    var r when r.StartsWith("linux", StringComparison.Ordinal) => [$"{id}-{channel}.AppImage"],
                    var r when r.StartsWith("osx", StringComparison.Ordinal) => [$"{id}-{channel}-Setup.pkg", $"{id}-{channel}-Portable.zip"],
                    _ => [$"{id}-{channel}-Setup.exe", $"{id}-{channel}-Portable.zip"],
                });
                break;
            case ("hdiutil", "create"):
                Touch(Path.GetDirectoryName(args[^1])!, Path.GetFileName(args[^1]));
                break;
            case (_, "package"):
                Touch(Value(args, "--target"), "app." + Value(args, "--packager"));
                break;
        }
        return 0;
    }

    public (int Exit, string Output) Capture(ProcessSpec spec)
    {
        Calls.Add(spec);
        if (OnCapture?.Invoke(spec) is { } answer)
        {
            return answer;
        }
        var obj = Path.Combine(root, "src", "CheeseTest", "obj").Replace("\\", "\\\\", StringComparison.Ordinal);
        return (0, $$"""
            { "Properties": { "CheeseAppName": "CheeseTest", "AssemblyName": "CheeseTest", "Authors": "CheeseSolutions contributors",
              "CheeseAppIco": "{{obj}}/CheeseTest.ico", "CheeseAppIcns": "{{obj}}/CheeseTest.icns", "CheeseAppPng": "{{obj}}/CheeseTest.png" } }
            """);
    }

    public string? Find(string program) => OnPath.Contains(program) ? "/usr/bin/" + program : null;

    public static string Value(IReadOnlyList<string> args, string name) => args[args.ToList().IndexOf(name) + 1];

    private static void Touch(string folder, params string[] names)
    {
        Directory.CreateDirectory(folder);
        foreach (var name in names)
        {
            File.WriteAllText(Path.Combine(folder, name), name);
        }
    }
}
