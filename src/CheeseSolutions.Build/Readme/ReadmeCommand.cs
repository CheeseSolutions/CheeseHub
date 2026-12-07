using CheeseSolutions.Build.Doctor;

namespace CheeseSolutions.Build.Readme;

/// <summary>
/// <c>cheese readme</c>: regenerates the <c>cheese:*</c> blocks of README.md (docs/standards/readme.md). A missing block
/// is an error: the tool never decides where one goes. Never commits.
/// </summary>
internal sealed class ReadmeCommand(string root, TextWriter output)
{
    /// <summary>True when a block differs (rewritten, or with <paramref name="check"/> only reported).</summary>
    public bool Run(bool check)
    {
        var repo = new Repo(root);
        var readme = repo.Read("README.md") ?? throw new CommandException("there is no README.md.");
        var (inputs, problem) = ReadmeInputs.For(repo, CheeseJson.LoadOrThrow(root));
        if (inputs is null)
        {
            throw new CommandException(problem!);
        }
        var (text, changed, missing) = ReadmeBlocks.Render(readme, inputs);
        if (missing.Count > 0)
        {
            throw new CommandException($"README.md has no {string.Join(", ", missing.Select(m => $"<!-- cheese:{m} --> … <!-- /cheese:{m} -->"))} block; add it where docs/standards/readme.md puts it.");
        }
        foreach (var name in ReadmeBlocks.Names)
        {
            output.WriteLine($"{(changed.Contains(name) ? check ? "differs  " : "written  " : "unchanged")}  {name}");
        }
        if (changed.Count > 0 && !check)
        {
            File.WriteAllText(Path.Combine(root, "README.md"), text);
        }
        return changed.Count > 0;
    }
}
