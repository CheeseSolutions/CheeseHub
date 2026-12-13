using CheeseSolutions.Build.Package;

namespace CheeseSolutions.Build.Tests;

public sealed class MetainfoTests : IDisposable
{
    private const string Id = "io.github.CheeseSolutions.CheeseTest";

    private const string Xml = """
        <?xml version="1.0" encoding="UTF-8"?>
        <component type="desktop-application">
          <id>io.github.CheeseSolutions.CheeseTest</id>
          <name>CheeseTest</name>
          <summary>A test's "app"</summary>
          <summary xml:lang="de">Eine Test-App</summary>
          <description>
            <p>
              First paragraph,
              over two lines.
            </p>
            <ul><li>a list item</li></ul>
            <p>Second.</p>
          </description>
          <categories><category>Development</category><category>Utility</category></categories>
          <keywords><keyword>test</keyword><keyword>version control</keyword><keyword xml:lang="de">Prüfung</keyword></keywords>
        </component>
        """;

    private readonly AppRepo _repo = new();

    public void Dispose() => _repo.Dispose();

    [Fact]
    public void Turns_each_list_item_into_a_sentence()
    {
        var info = Metainfo.Parse(Xml.Replace("<li>a list item</li>", "<li>Guitar and bass</li><li>A tuner.</li><li>C# plugins</li>", StringComparison.Ordinal));

        Assert.Equal("First paragraph, over two lines. Guitar and bass. A tuner. C# plugins. Second.", info.Description);
    }

    [Fact]
    public void Reads_the_untranslated_values()
    {
        var info = Metainfo.Parse(Xml);

        Assert.Equal("A test's \"app\"", info.Summary);
        Assert.Equal("First paragraph, over two lines. a list item. Second.", info.Description);
        Assert.Equal(["Development", "Utility"], info.Categories);
        Assert.Equal(["test", "version control"], info.Keywords);
        Assert.Empty(info.Gaps());
    }

    [Fact]
    public void Tokens_are_escaped_for_the_file_they_go_into()
    {
        var info = Metainfo.Parse(Xml);

        Assert.Equal("A test''s \"app\"", info.Tokens("CheeseTest.locale.en-US.yaml")["SUMMARY"]);
        Assert.Equal("A test'\\''s \"app\"", info.Tokens("PKGBUILD")["SUMMARY"]);
        Assert.Equal("A test's \"app\"", info.Tokens("notes.txt")["SUMMARY"]);
        Assert.Equal("['test', 'version-control']", info.Tokens("PKGBUILD")["TAGS"]);
    }

    [Fact]
    public void The_packaged_desktop_file_takes_its_text_from_the_metainfo()
    {
        var desktop = Metainfo.Parse(Xml).Desktop("[Desktop Entry]\nType=Application\nName=Old\nGenericName=Test app\nExec=cheesetest %F\n", "CheeseTest");

        Assert.Equal(
            "[Desktop Entry]\nName=CheeseTest\nComment=A test's \"app\"\nCategories=Development;Utility;\nKeywords=test;version control;\n"
            + "Type=Application\nGenericName=Test app\nExec=cheesetest %F\n",
            desktop);
    }

    [Fact]
    public void Missing_parts_are_named()
    {
        var info = Metainfo.Parse("<component><summary>x</summary></component>");

        Assert.Equal(["a <description> paragraph", "<categories>", "<keywords>"], info.Gaps());
    }

    [Fact]
    public void Doctor_wants_the_metainfo_and_no_copies_of_it()
    {
        _repo.Write("packaging/linux/nfpm.yaml", "description: '@SUMMARY@'\n");
        Assert.Equal(["metadata"], _repo.WarningIds());

        _repo.Write($"packaging/linux/{Id}.metainfo.xml", Xml);
        Assert.Empty(_repo.WarningIds());

        _repo.Write($"packaging/linux/{Id}.desktop", "[Desktop Entry]\nName=CheeseTest\nComment=Old text\nExec=cheesetest\n");
        _repo.Write("packaging/winget/CheeseSolutions.CheeseTest.locale.en-US.yaml.in", "ShortDescription: '@SUMMARY@'\nDescription: Hand-written\nTags: @TAGS@\n");
        _repo.Write("packaging/aur/PKGBUILD.in", "pkgdesc='Hand-written'\n");
        _repo.Write("packaging/linux/nfpm.yaml", "description: Hand-written\n");
        _repo.Write("cheese.json", """{ "app": { "project": "src/CheeseTest", "categories": "Development" } }""");

        var messages = _repo.Doctor().Warnings.Where(f => f.Id == "metadata-copy").Select(f => f.Message).ToList();
        Assert.Equal(5, messages.Count);
        Assert.Contains(messages, m => m.Contains("cheese.json app.categories", StringComparison.Ordinal));
        Assert.Contains(messages, m => m.Contains("sets Name, Comment", StringComparison.Ordinal));
        Assert.Contains(messages, m => m.Contains("Description is not @DESCRIPTION@", StringComparison.Ordinal));
        Assert.Contains(messages, m => m.Contains("pkgdesc is not @SUMMARY@", StringComparison.Ordinal));
        Assert.Contains(messages, m => m.Contains("nfpm.yaml", StringComparison.Ordinal));
    }
}
