using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using SkiaSharp;

namespace CheeseSolutions.IconGen;

/// <summary>
/// A master icon in the suite's plain SVG form (CheeseHub docs/standards/icons-branding.md): a viewBox, one
/// <c>&lt;style&gt;</c> block of <c>.role { fill: #rrggbb; }</c> rules and <c>&lt;path d class&gt;</c> elements. Anything else is
/// refused, so a master that strays from the standard fails the build instead of rendering differently.
/// </summary>
internal sealed partial class SvgIcon : IIconSource
{
    private static readonly XNamespace SvgNamespace = "http://www.w3.org/2000/svg";

    private readonly SKRect _viewBox;
    private readonly List<(SKPath Path, SKColor Color)> _shapes;

    private SvgIcon(SKRect viewBox, List<(SKPath Path, SKColor Color)> shapes)
    {
        _viewBox = viewBox;
        _shapes = shapes;
    }

    // Vector: every size is sharp.
    public int MaxSize => int.MaxValue;

    public static SvgIcon Parse(string file, string text)
    {
        XDocument document;
        try
        {
            document = XDocument.Parse(text, LoadOptions.SetLineInfo);
        }
        catch (XmlException e)
        {
            throw new IconException(file, $"not well-formed XML: {e.Message}");
        }

        var root = document.Root!;
        if (root.Name != SvgNamespace + "svg")
        {
            throw new IconException(file, "the root element must be <svg> in the SVG namespace");
        }
        CheckAttributes(file, root, "viewBox", "width", "height");
        var viewBox = ParseViewBox(file, root);

        var colors = new Dictionary<string, SKColor>(StringComparer.Ordinal);
        var shapes = new List<(SKPath, SKColor)>();
        var paths = new List<XElement>();
        foreach (var element in root.Elements())
        {
            if (element.Name == SvgNamespace + "style")
            {
                ParseStyle(file, element.Value, colors);
            }
            else if (element.Name == SvgNamespace + "path")
            {
                paths.Add(element);
            }
            else if (element.Name != SvgNamespace + "title" && element.Name != SvgNamespace + "desc")
            {
                throw new IconException(file, $"<{element.Name.LocalName}> is not allowed: the master has only <style> and <path> elements");
            }
        }

        foreach (var element in paths)
        {
            CheckAttributes(file, element, "d", "class");
            var role = (string?)element.Attribute("class")
                ?? throw new IconException(file, $"a <path> has no class (line {LineOf(element)}): its colour comes from its role class");
            if (!colors.TryGetValue(role, out var color))
            {
                throw new IconException(file, $"class '{role}' has no rule in the <style> block (line {LineOf(element)})");
            }
            var path = SKPath.ParseSvgPathData((string?)element.Attribute("d") ?? "")
                ?? throw new IconException(file, $"a <path> has invalid path data (line {LineOf(element)})");
            shapes.Add((path, color));
        }

        if (shapes.Count == 0)
        {
            throw new IconException(file, "the icon has no <path> elements");
        }
        return new SvgIcon(viewBox, shapes);
    }

    public void Draw(SKCanvas canvas, int size)
    {
        canvas.Save();
        canvas.Scale(size / _viewBox.Width, size / _viewBox.Height);
        canvas.Translate(-_viewBox.Left, -_viewBox.Top);
        using var paint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill };
        foreach (var (path, color) in _shapes)
        {
            paint.Color = color;
            canvas.DrawPath(path, paint);
        }
        canvas.Restore();
    }

    public void Dispose()
    {
        foreach (var (path, _) in _shapes)
        {
            path.Dispose();
        }
    }

    private static SKRect ParseViewBox(string file, XElement root)
    {
        var value = (string?)root.Attribute("viewBox")
            ?? throw new IconException(file, "<svg> needs a viewBox");
        var parts = value.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries);
        var numbers = new float[4];
        if (parts.Length != 4
            || !parts.Select((p, i) => float.TryParse(p, NumberStyles.Float, CultureInfo.InvariantCulture, out numbers[i])).All(ok => ok))
        {
            throw new IconException(file, $"viewBox '{value}' is not four numbers");
        }
        if (numbers[2] <= 0 || numbers[3] <= 0)
        {
            throw new IconException(file, $"viewBox '{value}' has no area");
        }
        if (numbers[2] != numbers[3])
        {
            throw new IconException(file, $"viewBox '{value}' is not square");
        }
        return SKRect.Create(numbers[0], numbers[1], numbers[2], numbers[3]);
    }

    private static void ParseStyle(string file, string css, Dictionary<string, SKColor> colors)
    {
        var withoutComments = CommentRegex().Replace(css, "");
        foreach (Match rule in RuleRegex().Matches(withoutComments))
        {
            var role = rule.Groups["role"].Value;
            if (!SKColor.TryParse(rule.Groups["color"].Value, out var color))
            {
                throw new IconException(file, $"'.{role}' has an unreadable colour '{rule.Groups["color"].Value}'");
            }
            if (!colors.TryAdd(role, color))
            {
                throw new IconException(file, $"'.{role}' is defined twice in the <style> block");
            }
        }
        if (!string.IsNullOrWhiteSpace(RuleRegex().Replace(withoutComments, "")))
        {
            throw new IconException(file, "the <style> block may only hold rules of the form '.role { fill: #rrggbb; }'");
        }
    }

    private static void CheckAttributes(string file, XElement element, params string[] allowed)
    {
        foreach (var attribute in element.Attributes())
        {
            if (attribute.IsNamespaceDeclaration || allowed.Contains(attribute.Name.LocalName) && attribute.Name.Namespace == XNamespace.None)
            {
                continue;
            }
            throw new IconException(file, $"attribute '{attribute.Name.LocalName}' is not allowed on <{element.Name.LocalName}> (line {LineOf(element)})");
        }
    }

    private static int LineOf(XElement element) => ((IXmlLineInfo)element).LineNumber;

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex CommentRegex();

    [GeneratedRegex(@"\.(?<role>[A-Za-z_][\w-]*)\s*\{\s*fill\s*:\s*(?<color>#[0-9A-Fa-f]{3,8})\s*;?\s*\}")]
    private static partial Regex RuleRegex();
}
