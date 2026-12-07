using CheeseSolutions.Build.Changes;

namespace CheeseSolutions.Build.Tests;

/// <summary>A throwaway git repo with one commit, for the changes and version commands; the clock is 2026-12-07.</summary>
internal sealed class GitRepo : IDisposable
{
    public GitRepo()
    {
        Root = Directory.CreateTempSubdirectory("cheese-changes-").FullName;
        Git("init", "-q", "-b", "main");
        Write("src/App/Program.cs", "// app\n");
        Commit("initial");
    }

    public string Root { get; }

    public string Output { get; private set; } = "";

    public string Error { get; private set; } = "";

    public void Write(string path, string text)
    {
        var full = Path.Combine(Root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, text);
    }

    public string Read(string path) => File.ReadAllText(Path.Combine(Root, path));

    public bool Exists(string path) => File.Exists(Path.Combine(Root, path));

    public void Fragment(string slug, string type, string text = "Something users notice.", bool breaking = false) =>
        Write($"changes/unreleased/{slug}.md", $"---\ntype: {type}\n{(breaking ? "breaking: true\n" : "")}---\n{text}\n");

    public void Commit(string message)
    {
        Git("add", "-A");
        Git("-c", "user.name=Test", "-c", "user.email=test@example.invalid", "commit", "-q", "--allow-empty", "-m", message);
    }

    public void Tag(string tag) => Git("tag", tag);

    public string Git(params string[] args) => new Build.Git(Root).Run(args);

    /// <summary>Runs <c>cheese &lt;args&gt;</c> in the repo; stdout and stderr land in <see cref="Output"/> and <see cref="Error"/>.</summary>
    public int Cheese(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exit = new ChangesCommand(Root, output, error, new FixedClock()).Run(args);
        Output = output.ToString().Replace("\r\n", "\n", StringComparison.Ordinal);
        Error = error.ToString();
        return exit;
    }

    public void Dispose()
    {
        // git makes its object files read-only, which Directory.Delete refuses on Windows.
        foreach (var file in Directory.EnumerateFiles(Root, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }
        Directory.Delete(Root, recursive: true);
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 7, 23, 30, 0, TimeSpan.Zero);
    }
}
