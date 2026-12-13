using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace CheeseSolutions.Build.Package;

/// <summary>
/// The app's packaging metadata, written once in its AppStream metainfo (P8 Q3,
/// <c>packaging/linux/&lt;app-id&gt;.metainfo.xml</c>): the summary, the description, the freedesktop categories and the
/// search keywords. <c>cheese package</c> and <c>cheese manifests</c> fill every other format from it (the desktop
/// file, nfpm, winget, the PKGBUILD); the SDK puts the same values into <c>CheeseApp</c> for the app's own launcher entry.
/// </summary>
internal sealed record Metainfo(string Name, string Summary, IReadOnlyList<string> Paragraphs, IReadOnlyList<string> Categories, IReadOnlyList<string> Keywords)
{
    public static string RelativePath(string appId) => $"packaging/linux/{appId}.metainfo.xml";

    /// <summary>The metainfo of <paramref name="appId"/> in <paramref name="root"/>; null when the file is missing.</summary>
    public static Metainfo? Load(string root, string appId)
    {
        var path = Path.Combine(root, RelativePath(appId));
        return File.Exists(path) ? Parse(File.ReadAllText(path)) : null;
    }

    /// <summary>Reads the untranslated values (elements without <c>xml:lang</c>). Throws <see cref="CommandException"/> on bad XML.</summary>
    public static Metainfo Parse(string xml)
    {
        XElement component;
        try
        {
            component = XDocument.Parse(xml).Root ?? throw new CommandException("the metainfo is empty.");
        }
        catch (XmlException e)
        {
            throw new CommandException($"the metainfo is not valid XML: {e.Message}");
        }
        static bool Untranslated(XElement e) => e.Attribute(XNamespace.Xml + "lang") is null;
        string Text(string name) => Clean(component.Elements(name).FirstOrDefault(Untranslated)?.Value);
        var description = component.Element("description");
        return new(
            Text("name"),
            Text("summary"),
            description?.Elements().Where(Untranslated).Select(Block).Where(p => p.Length > 0).ToList() ?? [],
            component.Element("categories")?.Elements("category").Select(c => Clean(c.Value)).Where(c => c.Length > 0).ToList() ?? [],
            component.Element("keywords")?.Elements("keyword").Where(Untranslated).Select(k => Clean(k.Value)).Where(k => k.Length > 0).ToList() ?? []);
    }

    /// <summary>The description's paragraphs and lists, in order, as one line (winget's Description, nfpm's long description).</summary>
    public string Description => string.Join(" ", Paragraphs);

    /// <summary>winget's tags: the keywords in lower case, spaces as hyphens, as a YAML flow list of quoted strings.</summary>
    public string Tags => "[" + string.Join(", ", Keywords.Select(k => k.ToLowerInvariant().Replace(' ', '-')).Distinct(StringComparer.Ordinal)
        .Select(t => "'" + t.Replace("'", "''", StringComparison.Ordinal) + "'")) + "]";

    /// <summary>
    /// The tokens <c>@SUMMARY@</c>, <c>@DESCRIPTION@</c> and <c>@TAGS@</c> for the template <paramref name="fileName"/>.
    /// Text is escaped for where it stands: in YAML (<c>.yaml</c>, <c>.yml</c>) inside single quotes, in a
    /// <c>PKGBUILD</c> inside shell single quotes. <c>@TAGS@</c> is a whole YAML value, never quoted.
    /// </summary>
    public IReadOnlyDictionary<string, string> Tokens(string fileName)
    {
        Func<string, string> escape =
            fileName.Contains(".yaml", StringComparison.Ordinal) || fileName.Contains(".yml", StringComparison.Ordinal)
                ? t => t.Replace("'", "''", StringComparison.Ordinal)
                : fileName.StartsWith("PKGBUILD", StringComparison.Ordinal)
                    ? t => t.Replace("'", "'\\''", StringComparison.Ordinal)
                    : t => t;
        return new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["SUMMARY"] = escape(Summary),
            ["DESCRIPTION"] = escape(Description),
            ["TAGS"] = Tags,
        };
    }

    /// <summary>What is missing for the other formats, for doctor; empty when nothing is.</summary>
    public IEnumerable<string> Gaps()
    {
        if (Summary.Length == 0) yield return "<summary>";
        if (Paragraphs.Count == 0) yield return "a <description> paragraph";
        if (Categories.Count == 0) yield return "<categories>";
        if (Keywords.Count == 0) yield return "<keywords>";
    }

    /// <summary>
    /// The desktop file as packaged: <paramref name="desktop"/> (the committed one, which leaves these out) with Name,
    /// Comment, Categories and Keywords from the metainfo, right after the <c>[Desktop Entry]</c> line.
    /// </summary>
    public string Desktop(string desktop, string appName)
    {
        var lines = desktop.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n').ToList();
        lines.RemoveAll(l => DesktopKeys.Any(k => l.StartsWith(k + "=", StringComparison.Ordinal)));
        var header = lines.FindIndex(l => l.Trim() == "[Desktop Entry]");
        lines.InsertRange(header + 1,
        [
            "Name=" + appName,
            "Comment=" + Summary,
            "Categories=" + string.Concat(Categories.Select(c => c + ";")),
            "Keywords=" + string.Concat(Keywords.Select(k => k + ";")),
        ]);
        var text = new StringBuilder(string.Join("\n", lines).TrimEnd('\n')).Append('\n');
        return text.ToString();
    }

    /// <summary>The desktop file keys the metainfo supplies; the committed file MUST NOT set them (doctor).</summary>
    public static readonly string[] DesktopKeys = ["Name", "Comment", "Categories", "Keywords"];

    /// <summary>A description block on one line: a paragraph as it is, a list as its items, each a sentence.</summary>
    private static string Block(XElement block)
    {
        if (block.Name.LocalName is not ("ul" or "ol"))
        {
            return block.Name.LocalName == "p" ? Clean(block.Value) : "";
        }
        var items = block.Elements("li").Select(li => Clean(li.Value)).Where(i => i.Length > 0).ToList();
        if (items.Count == 0)
        {
            return "";
        }
        // Each item becomes a sentence: joined by semicolons, items that start with a capital read wrongly.
        return string.Join(" ", items.Select(i => i[^1] is '.' or '!' or '?' ? i : i + "."));
    }

    private static string Clean(string? text) => string.Join(" ", (text ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
