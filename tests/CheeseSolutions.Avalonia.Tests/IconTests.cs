using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;

namespace CheeseSolutions.Avalonia.Tests;

public sealed class IconTests
{
    [Fact]
    public void Generated_icons_match_the_svgs()
    {
        var expected = IconCodeGen.Generate(IconCodeGen.IconsDir);
        if (Environment.GetEnvironmentVariable("CHEESE_REGENERATE_ICONS") == "1")
        {
            File.WriteAllText(IconCodeGen.GeneratedPath, expected);
        }
        Assert.Equal(expected, File.ReadAllText(IconCodeGen.GeneratedPath).ReplaceLineEndings("\n"));
    }

    [Fact]
    public void Names_are_pascal_case_of_the_lucide_names()
    {
        Assert.Equal("ChevronDown", IconCodeGen.MemberName("chevron-down"));
        Assert.Equal("Trash2", IconCodeGen.MemberName("trash-2"));
        Assert.Equal("PictureInPicture2", IconCodeGen.MemberName("picture-in-picture-2"));
    }

    [Fact]
    public void Circles_and_rounded_rects_become_paths()
    {
        const string svg = """<svg xmlns="http://www.w3.org/2000/svg"><circle cx="12" cy="12" r="3" /><rect x="2" y="4" width="20" height="16" rx="2" /></svg>""";
        Assert.Equal(
            "M9 12A3 3 0 1 0 15 12A3 3 0 1 0 9 12Z M4 4H20A2 2 0 0 1 22 6V18A2 2 0 0 1 20 20H4A2 2 0 0 1 2 18V6A2 2 0 0 1 4 4Z",
            IconCodeGen.PathData(svg));
    }

    [Theory]
    [InlineData("m19 12-7 7-7-7", "M19 12l-7 7-7-7")]
    [InlineData("m15 18-6-6 6-6", "M15 18l-6-6 6-6")]
    [InlineData("M12 5v14", "M12 5v14")]
    [InlineData("m2 2 h4", "M2 2h4")]
    [InlineData("m.5 1.5-1 1", "M.5 1.5l-1 1")]
    public void A_leading_relative_move_becomes_absolute(string d, string expected) => Assert.Equal(expected, IconCodeGen.AbsoluteStart(d));

    [Fact]
    public void Other_elements_are_refused()
    {
        const string svg = """<svg xmlns="http://www.w3.org/2000/svg"><line x1="0" y1="0" x2="1" y2="1" /></svg>""";
        Assert.Throws<InvalidOperationException>(() => IconCodeGen.PathData(svg));
    }

    [AvaloniaFact]
    public void Every_icon_parses_and_stays_in_the_24_unit_box()
    {
        foreach (var (name, _) in Icons.PathData)
        {
            var bounds = Icons.Find(name)!.Bounds;
            // The headless platform measures arcs by their end points only, so a row of dots can be 0 high here.
            Assert.True(bounds.Width > 0 || bounds.Height > 0, name);
            Assert.True(bounds.X >= -0.5 && bounds.Y >= -0.5 && bounds.Right <= 24.5 && bounds.Bottom <= 24.5, $"{name}: {bounds}");
        }
        Assert.Same(Icons.Play, Icons.Find("play"));
        Assert.Null(Icons.Find("no-such-icon"));
    }

    [AvaloniaFact]
    public void Icon_draws_in_the_inherited_foreground_centred()
    {
        var icon = new Icon { Data = Icons.Square, Width = 48, Height = 24 };
        var window = new Window { Width = 100, Height = 100, Foreground = Brushes.Red, Content = icon };
        window.Show();
        Assert.Equal(new Size(48, 24), icon.Bounds.Size);
        Assert.Same(Brushes.Red, icon.Foreground);
        var free = new Icon();
        free.Measure(new Size(100, 100));
        Assert.Equal(new Size(16, 16), free.DesiredSize);
    }

    [AvaloniaFact]
    public void Filled_glyphs_are_filled_and_stroked_so_their_lines_stay()
    {
        var icon = new Icon { Data = Icons.SkipForward, Filled = true, Foreground = global::Avalonia.Media.Brushes.Red };
        var window = new global::Avalonia.Controls.Window { Content = icon };
        window.Show();
        var group = new global::Avalonia.Media.DrawingGroup();
        using (var context = group.Open()) icon.Render(context);
        var drawing = Flatten(group).Single();
        Assert.NotNull(drawing.Brush);
        Assert.NotNull(drawing.Pen);

        static IEnumerable<global::Avalonia.Media.GeometryDrawing> Flatten(global::Avalonia.Media.Drawing d) => d switch
        {
            global::Avalonia.Media.GeometryDrawing g => [g],
            global::Avalonia.Media.DrawingGroup g => g.Children.SelectMany(Flatten),
            _ => [],
        };
    }
}
