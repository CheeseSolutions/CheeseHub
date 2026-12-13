namespace CheeseSolutions.Build.Tests;

public sealed class DoctorTests : IDisposable
{
    private readonly AppRepo _repo = new();

    public void Dispose() => _repo.Dispose();

    [Fact]
    public void Conforming_repo_has_no_warnings() => Assert.Empty(_repo.WarningIds());

    [Fact]
    public void Readme_images_missing_from_the_repo_are_reported()
    {
        var readme = _repo.Read("README.md");
        _repo.Write("packaging/icon/icon.svg", "<svg />");
        _repo.Write("docs/shot.png", "");
        _repo.Write("README.md", readme.Replace("## Screenshots\n", """
            <img src="packaging/icon/icon.svg" width="128" alt="icon">
            ## Screenshots
            ![Dark](./docs/shot.png) ![Badge](https://img.shields.io/badge/x-y-blue)

            """, StringComparison.Ordinal));
        Assert.Empty(_repo.WarningIds());

        _repo.Delete("packaging/icon/icon.svg");
        _repo.Delete("docs/shot.png");
        var warning = Assert.Single(_repo.Doctor().Warnings);

        Assert.Equal("readme-image", warning.Id);
        Assert.Contains("packaging/icon/icon.svg, ./docs/shot.png", warning.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Ci_on_label_events_is_reported()
    {
        _repo.Write(".github/workflows/ci.yml", "on:\n  pull_request:\n    types: [opened, synchronize, reopened]\n");
        Assert.Empty(_repo.WarningIds());

        _repo.Write(".github/workflows/ci.yml", "on:\n  pull_request:\n    types: [opened, synchronize, reopened, labeled, unlabeled]\n");
        Assert.Equal(["ci-label-events"], _repo.WarningIds());
    }

    [Fact]
    public void A_claude_md_without_the_suite_import_is_reported()
    {
        _repo.Write("CLAUDE.md", "# CheeseTest\n\nSee @.claude/suite.md for the rules.\n");
        Assert.Equal(["claude-suite-import"], _repo.WarningIds());

        _repo.Write("CLAUDE.md", "# CheeseTest\n   @.claude/suite.md   \nThe app's own notes.\n");
        Assert.Empty(_repo.WarningIds());
    }

    [Fact]
    public void The_suite_ai_files_are_managed()
    {
        _repo.Write(".claude/suite.md", "# My own rules\n");
        Assert.Equal(["managed-file:.claude/suite.md"], _repo.WarningIds());
    }

    [Fact]
    public void Old_sdk_and_missing_pin_are_reported()
    {
        _repo.Write("global.json", """{ "sdk": { "version": "10.0.100" } }""");

        Assert.Equal(["sdk-version", "sdk-pin", "test-runner"], _repo.WarningIds());
    }

    [Fact]
    public void Hub_pins_out_of_lockstep_are_reported()
    {
        _repo.Write(".github/workflows/ci.yml", "jobs:\n  ci:\n    uses: CheeseSolutions/CheeseHub/.github/workflows/app-ci.yml@v0.1.0\n");
        Assert.Empty(_repo.WarningIds());

        _repo.Write(".github/workflows/release.yml", "jobs:\n  release:\n    uses: CheeseSolutions/CheeseHub/.github/workflows/app-release.yml@v0.2.0\n");
        var warning = Assert.Single(_repo.Doctor().Warnings);

        Assert.Equal("hub-lockstep", warning.Id);
        Assert.Contains("0.2.0 (.github/workflows/release.yml)", warning.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Missing_sdk_imports_are_reported()
    {
        _repo.Write("Directory.Build.targets", "<Project />");
        _repo.Write("Directory.Packages.props", "<Project />");

        Assert.Equal(["sdk-import", "package-baseline"], _repo.WarningIds());
    }

    [Fact]
    public void Sdk_setting_set_again_is_an_override_naming_every_file()
    {
        _repo.Write("Directory.Build.props", """
            <Project>
              <Import Project="Sdk.props" Sdk="CheeseSolutions.Sdk" />
              <PropertyGroup><CheeseAppName>CheeseTest</CheeseAppName><AnalysisLevel>latest</AnalysisLevel></PropertyGroup>
            </Project>
            """);
        _repo.Write("src/CheeseTest/CheeseTest.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><CheeseAppIcon>icon.svg</CheeseAppIcon><AnalysisLevel>latest</AnalysisLevel><LangVersion>latest</LangVersion></PropertyGroup>
            </Project>
            """);

        var warnings = _repo.Doctor().Warnings;

        Assert.Equal(["sdk-override:AnalysisLevel"], warnings.Select(f => f.Id));
        Assert.Contains("Directory.Build.props, src/CheeseTest/CheeseTest.csproj", warnings[0].Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Cheese_json_app_id_must_match_the_sdk_app_id()
    {
        _repo.Write("cheese.json", """{ "app": { "id": "io.github.CheeseSolutions.CheeseTest" } }""");
        Assert.Empty(_repo.WarningIds());

        _repo.Write("cheese.json", """{ "app": { "id": "io.github.Someone.CheeseTest" } }""");
        Assert.Equal(["app-id"], _repo.WarningIds());

        _repo.Write("Directory.Build.props", """
            <Project>
              <Import Project="Sdk.props" Sdk="CheeseSolutions.Sdk" />
              <PropertyGroup><CheeseAppName>CheeseTest</CheeseAppName><CheeseAppId>io.github.Someone.CheeseTest</CheeseAppId></PropertyGroup>
            </Project>
            """);
        Assert.Empty(_repo.WarningIds());
    }

    [Fact]
    public void Platform_tfm_is_fine_but_an_old_tfm_is_not()
    {
        _repo.Write("src/Android/Android.csproj", """<Project><PropertyGroup><TargetFramework>net11.0-android</TargetFramework></PropertyGroup></Project>""");
        Assert.Empty(_repo.WarningIds());

        _repo.Write("src/Old/Old.csproj", """<Project><PropertyGroup><TargetFrameworks>net11.0;net10.0</TargetFrameworks></PropertyGroup></Project>""");
        Assert.Equal(["tfm"], _repo.WarningIds());
    }

    [Fact]
    public void Package_moved_off_the_baseline_is_reported()
    {
        _repo.Write("Directory.Packages.props", """
            <Project>
              <Import Project="CheeseSolutions.Packages.props" Sdk="CheeseSolutions.Sdk" />
              <ItemGroup><PackageVersion Include="Own" Version="1.0.0" /><PackageVersion Update="xunit.v3" Version="4.0.3" /></ItemGroup>
            </Project>
            """);

        Assert.Equal(["package-override:xunit.v3"], _repo.WarningIds());
    }

    [Fact]
    public void Old_test_packages_are_reported()
    {
        _repo.Write("tests/CheeseTest.Tests/CheeseTest.Tests.csproj", """
            <Project><ItemGroup><PackageReference Include="xunit" /><PackageReference Include="Microsoft.NET.Test.Sdk" /></ItemGroup></Project>
            """);

        Assert.Equal(["test-framework"], _repo.WarningIds());
    }

    [Fact]
    public void Managed_file_compares_content_not_line_endings()
    {
        _repo.Write(".editorconfig", File.ReadAllText(Path.Combine(_repo.Root, ".editorconfig")).Replace("\n", "\r\n", StringComparison.Ordinal));
        Assert.Empty(_repo.WarningIds());

        _repo.Write(".editorconfig", "root = true\n");
        _repo.Delete(".gitattributes");
        Assert.Equal(["managed-file:.editorconfig", "managed-file:.gitattributes"], _repo.WarningIds());
    }

    [Fact]
    public void Community_file_must_match_the_template_with_the_app_name()
    {
        _repo.Write("SECURITY.md", File.ReadAllText(Path.Combine(_repo.Root, "SECURITY.md")).Replace("CheeseTest", "OtherApp", StringComparison.Ordinal));

        Assert.Equal(["community-file:SECURITY.md"], _repo.WarningIds());
    }

    [Fact]
    public void Files_and_layout_are_checked()
    {
        _repo.Write("LICENSE", "MIT License\n");
        _repo.Delete("CLAUDE.md");
        _repo.Write("package.sh", "#!/bin/sh\n");
        _repo.Delete("dotnet-tools.json");
        _repo.Write("src/CheeseTest/CheeseTest.csproj", "<Project />");

        Assert.Equal(["license", "app-icon", "ai-docs", "layout-root-scripts", "cheese-tool"], _repo.WarningIds());
    }

    [Fact]
    public void Exception_moves_a_finding_out_of_the_warnings()
    {
        _repo.Write("package.sh", "#!/bin/sh\n");
        _repo.Write("cheese.json", """{ "exceptions": { "layout-root-scripts": "Packaging moves to the cheese tool in P3." } }""");

        var report = _repo.Doctor();

        Assert.Empty(report.Warnings);
        var (finding, reason) = Assert.Single(report.Excepted);
        Assert.Equal("layout-root-scripts", finding.Id);
        Assert.Equal("Packaging moves to the cheese tool in P3.", reason);
    }

    [Fact]
    public void Stale_exception_is_reported()
    {
        _repo.Write("cheese.json", """{ "exceptions": { "tfm": "old reason" } }""");

        Assert.Equal(["unused-exception:tfm"], _repo.WarningIds());
    }

    [Theory]
    [InlineData("""{ "exceptions": { "tfm": "" } }""")]
    [InlineData("""{ "exceptions": ["tfm"] }""")]
    [InlineData("not json")]
    public void Unusable_cheese_json_is_reported(string json)
    {
        _repo.Write("cheese.json", json);

        Assert.Equal(["cheese-json"], _repo.WarningIds());
    }

    [Fact]
    public void Markdown_lists_warnings_and_exceptions_in_tables()
    {
        _repo.Write("package.sh", "#!/bin/sh\n");
        _repo.Delete("CLAUDE.md");
        _repo.Write("cheese.json", """{ "exceptions": { "layout-root-scripts": "a | b" } }""");

        var md = _repo.Doctor().ToMarkdown();

        Assert.Contains("1 warning, 1 excepted.", md, StringComparison.Ordinal);
        Assert.Contains("| `ai-docs` | R20 |", md, StringComparison.Ordinal);
        Assert.Contains("| `layout-root-scripts` | R25 | a \\| b |", md, StringComparison.Ordinal);
    }
}
