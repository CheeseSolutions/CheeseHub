using CheeseSolutions.Build.Doctor;

namespace CheeseSolutions.Build.Tests;

/// <summary>A throwaway app repo that meets every check doctor makes; tests break one thing at a time.</summary>
internal sealed class AppRepo : IDisposable
{
    public AppRepo()
    {
        Root = Directory.CreateTempSubdirectory("cheese-doctor-").FullName;
        Write("global.json", """
            { "sdk": { "version": "11.0.100", "rollForward": "latestFeature" },
              "msbuild-sdks": { "CheeseSolutions.Sdk": "0.1.0" },
              "test": { "runner": "Microsoft.Testing.Platform" } }
            """);
        Write("Directory.Build.props", """
            <Project>
              <Import Project="Sdk.props" Sdk="CheeseSolutions.Sdk" />
              <PropertyGroup>
                <CheeseAppName>CheeseTest</CheeseAppName>
              </PropertyGroup>
            </Project>
            """);
        Write("Directory.Build.targets", """<Project><Import Project="Sdk.targets" Sdk="CheeseSolutions.Sdk" /></Project>""");
        Write("Directory.Packages.props", """<Project><Import Project="CheeseSolutions.Packages.props" Sdk="CheeseSolutions.Sdk" /></Project>""");
        Write("src/CheeseTest/CheeseTest.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><CheeseAppIcon>icon.svg</CheeseAppIcon></PropertyGroup>
            </Project>
            """);
        Write("tests/CheeseTest.Tests/CheeseTest.Tests.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup><PackageReference Include="xunit.v3" /></ItemGroup>
            </Project>
            """);
        foreach (var file in Checks.ManagedFiles)
        {
            Write(file, Templates.Read("templates/" + file));
        }
        foreach (var file in Checks.CommunityFiles)
        {
            Write(file, Templates.Read("templates/" + file).Replace("{{App}}", "CheeseTest", StringComparison.Ordinal));
        }
        Write("LICENSE", "                    GNU GENERAL PUBLIC LICENSE\n                       Version 3, 29 June 2007\n");
        Write("README.md", "# CheeseTest\n");
        Write("CLAUDE.md", "# CheeseTest\n");
        Write("changes/unreleased/.gitkeep", "");
        Write("CheeseTest.slnx", "<Solution />\n");
        Write("dotnet-tools.json", """{ "version": 1, "tools": { "cheesesolutions.build": { "version": "0.2.0", "commands": ["cheese"] } } }""");
    }

    public string Root { get; }

    public void Write(string path, string text)
    {
        var full = Path.Combine(Root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, text);
    }

    public void Delete(string path) => File.Delete(Path.Combine(Root, path));

    public Report Doctor() => Report.For(new Repo(Root));

    public IReadOnlyList<string> WarningIds() => [.. Doctor().Warnings.Select(f => f.Id)];

    public void Dispose() => Directory.Delete(Root, recursive: true);
}
