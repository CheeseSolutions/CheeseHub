using CheeseSolutions.Build.Doctor;

namespace CheeseSolutions.Build.Sync;

/// <summary>
/// <c>cheese sync</c>: writes the hub-owned files (<see cref="SyncedFiles"/>) into an app repo. A file excepted in
/// cheese.json is left alone; any other difference is overwritten (a local change belongs in the hub's copy or in an
/// exception). Never commits.
/// </summary>
internal sealed class SyncCommand(string root, TextWriter output)
{
    /// <summary>True when a file differs (written, or with <paramref name="check"/> only reported).</summary>
    public bool Run(bool check)
    {
        var repo = new Repo(root);
        var manifest = CheeseJson.LoadOrThrow(root);
        var app = Checks.AppName(repo);
        var differs = false;
        foreach (var file in SyncedFiles.For(app, Checks.HubVersion(repo)))
        {
            if (manifest.Exceptions.TryGetValue(file.Id, out var reason))
            {
                output.WriteLine($"skipped    {file.Path} (exception: {reason})");
                continue;
            }
            if (file.Expected is null)
            {
                throw new CommandException($"{file.Path} needs the app's name: set CheeseAppName in Directory.Build.props.");
            }
            if (repo.Read(file.Path) == file.Expected)
            {
                output.WriteLine($"unchanged  {file.Path}");
                continue;
            }
            differs = true;
            if (check)
            {
                output.WriteLine($"differs    {file.Path}");
                continue;
            }
            var full = Path.Combine(root, file.Path);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, file.Expected);
            output.WriteLine($"written    {file.Path}");
        }
        return differs;
    }
}
