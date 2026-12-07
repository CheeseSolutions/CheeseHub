using System.Diagnostics;

namespace CheeseSolutions.Build;

/// <summary>A program to run: its name (looked up on PATH) or path, arguments, folder and extra environment.</summary>
internal sealed record ProcessSpec(string File, IReadOnlyList<string> Args, string WorkingDirectory, IReadOnlyDictionary<string, string>? Environment = null)
{
    public override string ToString() => File + " " + string.Join(' ', Args.Select(a => a.Contains(' ', StringComparison.Ordinal) ? $"\"{a}\"" : a));
}

/// <summary>Runs external programs (dotnet, vpk, nfpm, hdiutil …). Tests replace it with a fake.</summary>
internal interface IProcessRunner
{
    /// <summary>Runs with the console inherited, so the program's own output and errors reach the user; the exit code.</summary>
    int Run(ProcessSpec spec);

    /// <summary>Runs and returns the exit code and stdout (stderr still reaches the console).</summary>
    (int Exit, string Output) Capture(ProcessSpec spec);

    /// <summary>The full path of a program on PATH, or null.</summary>
    string? Find(string program);
}

internal sealed class ProcessRunner(TextWriter log) : IProcessRunner
{
    public int Run(ProcessSpec spec)
    {
        log.WriteLine("> " + spec);
        log.Flush();
        using var process = Start(spec, capture: false);
        process.WaitForExit();
        return process.ExitCode;
    }

    public (int Exit, string Output) Capture(ProcessSpec spec)
    {
        using var process = Start(spec, capture: true);
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, output);
    }

    public string? Find(string program)
    {
        var extensions = OperatingSystem.IsWindows()
            ? (System.Environment.GetEnvironmentVariable("PATHEXT") ?? ".EXE;.CMD;.BAT").Split(';', StringSplitOptions.RemoveEmptyEntries)
            : [""];
        return (System.Environment.GetEnvironmentVariable("PATH") ?? "")
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .SelectMany(dir => extensions.Select(ext => Path.Combine(dir, program + ext)))
            .FirstOrDefault(File.Exists);
    }

    private static Process Start(ProcessSpec spec, bool capture)
    {
        var info = new ProcessStartInfo(spec.File) { UseShellExecute = false, WorkingDirectory = spec.WorkingDirectory, RedirectStandardOutput = capture };
        foreach (var arg in spec.Args)
        {
            info.ArgumentList.Add(arg);
        }
        foreach (var (key, value) in spec.Environment ?? new Dictionary<string, string>())
        {
            info.Environment[key] = value;
        }
        try
        {
            return Process.Start(info) ?? throw new CommandException($"could not start {spec.File}.");
        }
        catch (System.ComponentModel.Win32Exception e)
        {
            throw new CommandException($"could not start {spec.File}: {e.Message}");
        }
    }
}
