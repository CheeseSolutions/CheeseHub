using System.Text.Json.Nodes;
using System.Xml.Linq;

namespace CheeseSolutions.Build.Doctor;

/// <summary>Read-only view of an app repo for the checks. Paths are relative to the root, with forward slashes.</summary>
internal sealed class Repo(string root)
{
    private static readonly string[] ProjectFolders = ["src", "tests", "tools"];

    public string Root { get; } = root;

    public bool Exists(string path) => File.Exists(Full(path));

    public bool DirectoryExists(string path) => Directory.Exists(Full(path));

    public string? Read(string path) => Exists(path) ? Templates.Normalize(File.ReadAllText(Full(path))) : null;

    public XDocument? Xml(string path)
    {
        var text = Read(path);
        if (text is null)
        {
            return null;
        }
        try
        {
            return XDocument.Parse(text);
        }
        catch (System.Xml.XmlException)
        {
            return null;
        }
    }

    public JsonNode? Json(string path)
    {
        var text = Read(path);
        if (text is null)
        {
            return null;
        }
        try
        {
            return JsonNode.Parse(text, documentOptions: new() { CommentHandling = System.Text.Json.JsonCommentHandling.Skip, AllowTrailingCommas = true });
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }
    }

    /// <summary>Files directly in the root whose name matches <paramref name="pattern"/>.</summary>
    public IEnumerable<string> RootFiles(string pattern) =>
        Directory.EnumerateFiles(Root, pattern).Select(Path.GetFileName).OfType<string>().Order(StringComparer.Ordinal);

    /// <summary>Files directly in <paramref name="folder"/> whose name matches <paramref name="pattern"/>, as relative paths.</summary>
    public IEnumerable<string> FilesIn(string folder, string pattern) =>
        DirectoryExists(folder)
            ? Directory.EnumerateFiles(Full(folder), pattern).Select(p => Path.GetRelativePath(Root, p).Replace('\\', '/')).Order(StringComparer.Ordinal)
            : [];

    /// <summary>Every .csproj under src/, tests/ and tools/ (not bin/ or obj/).</summary>
    public IEnumerable<string> Projects() =>
        ProjectFolders.Where(DirectoryExists)
            .SelectMany(f => Directory.EnumerateFiles(Full(f), "*.csproj", SearchOption.AllDirectories))
            .Select(p => Path.GetRelativePath(Root, p).Replace('\\', '/'))
            .Where(p => !p.Split('/').Any(part => part is "bin" or "obj"))
            .Order(StringComparer.Ordinal);

    /// <summary>Every .cs file under <paramref name="folder"/> (not bin/ or obj/).</summary>
    public IEnumerable<string> SourcesUnder(string folder) =>
        DirectoryExists(folder)
            ? Directory.EnumerateFiles(Full(folder), "*.cs", SearchOption.AllDirectories)
                .Select(p => Path.GetRelativePath(Root, p).Replace('\\', '/'))
                .Where(p => !p[folder.Length..].Split('/').Any(part => part is "bin" or "obj"))
                .Order(StringComparer.Ordinal)
            : [];

    private string Full(string path) => Path.Combine(Root, path);
}
