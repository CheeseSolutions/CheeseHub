using System.Diagnostics;
using CheeseSolutions.Build.Changes;

namespace CheeseSolutions.Build;

/// <summary>Runs git in a repo. A failing git command throws <see cref="CommandException"/> with git's own message.</summary>
internal sealed class Git(string root)
{
    public string Run(params string[] args)
    {
        var info = new ProcessStartInfo("git")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            WorkingDirectory = root,
        };
        foreach (var arg in args)
        {
            info.ArgumentList.Add(arg);
        }
        using var process = Process.Start(info) ?? throw new CommandException("could not start git.");
        var stderr = process.StandardError.ReadToEndAsync();
        var stdout = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            throw new CommandException($"git {string.Join(' ', args)} failed: {stderr.Result.Trim()}");
        }
        return stdout;
    }

    public IEnumerable<string> Lines(params string[] args) =>
        Run(args).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>Every release tag <c>v&lt;semver&gt;</c>, stable and prerelease. Other tags are ignored.</summary>
    public IReadOnlyList<SemVer> ReleaseTags() =>
        [.. Lines("tag", "--list", "v*").Select(t => SemVer.Parse(t[1..])).OfType<SemVer>().Order()];
}
