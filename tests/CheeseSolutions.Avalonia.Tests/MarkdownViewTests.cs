using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using CheeseSolutions.Theme;

namespace CheeseSolutions.Avalonia.Tests;

/// <summary>The block and inline parsing (from CheeseGit's tests) and the themed rendering.</summary>
public sealed class MarkdownViewTests
{
    [Fact]
    public void Blocks_parse()
    {
        var blocks = MarkdownView.Parse("""
            ## Highlights

            - First item
              continued here
            - Second
              - Nested
            1. Numbered

            A paragraph
            on two lines.
            ```
            code *not* parsed
            ```
            """);
        Assert.Equal(
            [
                new(MarkdownView.BlockKind.Heading, "Highlights", 2),
                new(MarkdownView.BlockKind.Bullet, "First item continued here", 0),
                new(MarkdownView.BlockKind.Bullet, "Second", 0),
                new(MarkdownView.BlockKind.Bullet, "Nested", 1),
                new(MarkdownView.BlockKind.Numbered, "Numbered", 0, "1."),
                new(MarkdownView.BlockKind.Paragraph, "A paragraph on two lines."),
                new MarkdownView.Block(MarkdownView.BlockKind.Code, "code *not* parsed"),
            ],
            blocks);
    }

    [Fact]
    public void Inline_spans_parse()
    {
        var spans = MarkdownView.ParseInline("Use **bold**, *it*, `a*b` and [the page](https://x.invalid); snake_case and a * b stay.");
        Assert.Equal(
            [
                new("Use "),
                new("bold", Bold: true),
                new(", "),
                new("it", Italic: true),
                new(", "),
                new("a*b", Code: true),
                new(" and "),
                new("the page", Link: true),
                new("; snake_case and a * b stay."),
            ],
            spans);
    }

    [AvaloniaFact]
    public void Code_blocks_use_the_theme_and_the_suite_mono_font()
    {
        var theme = new CheeseTheme(Application.Current!, SuiteAccent.Amber, CheeseTheme.Light) { TransitionDuration = TimeSpan.Zero };
        var view = new MarkdownView { Markdown = "Intro\n\n```\nx = 1\n```" };
        var window = new Window { Content = view };
        window.Show();
        Assert.Equal(2, view.Children.Count);
        var border = Assert.IsType<Border>(view.Children[1]);
        Assert.Equal(theme.Color(ThemeKeys.Surface), ((ISolidColorBrush)border.Background!).Color);
        Assert.Equal(theme.Color(ThemeKeys.Border), ((ISolidColorBrush)border.BorderBrush!).Color);
        var code = Assert.IsType<SelectableTextBlock>(border.Child);
        Assert.Contains(TypeScale.MonoFonts[0], code.FontFamily.ToString(), StringComparison.Ordinal);
    }

    [AvaloniaFact]
    public void Changing_the_markdown_rebuilds_the_blocks()
    {
        var view = new MarkdownView { Markdown = "# A\n\nB" };
        Assert.Equal(2, view.Children.Count);
        view.Markdown = null;
        Assert.Empty(view.Children);
    }
}
