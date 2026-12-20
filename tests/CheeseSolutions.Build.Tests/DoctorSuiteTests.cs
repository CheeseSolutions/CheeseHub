using CheeseSolutions.Build.Doctor;

namespace CheeseSolutions.Build.Tests;

/// <summary>Doctor's checks of CI's test list and of the app's Velopack startup call.</summary>
public sealed class DoctorSuiteTests : IDisposable
{
    private readonly AppRepo _repo = new();

    public void Dispose() => _repo.Dispose();

    private void Ci(string suites) => _repo.Write(".github/workflows/ci.yml",
        "jobs:\n  ci:\n    uses: CheeseSolutions/CheeseHub/.github/workflows/app-ci.yml@v0.1.0\n    with:\n" + suites);

    private void TestMethods(int count) => _repo.Write("tests/CheeseTest.Tests/SomeTests.cs",
        "public class SomeTests\n{\n" + string.Concat(Enumerable.Range(0, count).Select(i =>
            (i % 3) switch { 0 => "    [Fact]\n", 1 => "    [Theory]\n    [InlineData(1)]\n", _ => "    [AvaloniaFact(Timeout = 5)]\n" } + $"    public void T{i}() {{ }}\n")) + "}\n");

    [Fact]
    public void A_test_project_ci_does_not_run_is_reported()
    {
        _repo.Write("tests/CheeseTest.More.Tests/CheeseTest.More.Tests.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\" />");
        _repo.Write("tests/Shared/Shared.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\" />"); // a helper, not a suite
        Ci("      # CheeseTest.More.Tests is too slow\n      test-suites: |\n        CheeseTest.Tests 5 --timeout 20m\n\n      xvfb: true\n");
        Assert.Equal(["ci-tests:CheeseTest.More.Tests"], _repo.WarningIds());

        Ci("      test-suites: |\n        CheeseTest.Tests 5\n        CheeseTest.More.Tests 1\n");
        Assert.Empty(_repo.WarningIds());
    }

    [Fact]
    public void A_project_another_workflow_runs_counts_as_run()
    {
        _repo.Write("tests/CheeseTest.More.Tests/CheeseTest.More.Tests.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\" />");
        Ci("      test-suites: |\n        CheeseTest.Tests 5\n");
        _repo.Write(".github/workflows/extra.yml", "jobs:\n  more:\n    steps:\n      - run: dotnet test --project tests/CheeseTest.More.Tests\n");
        Assert.Empty(_repo.WarningIds());
    }

    [Fact]
    public void Without_a_suite_list_everything_runs()
    {
        Ci("      xvfb: true\n");
        TestMethods(30);
        Assert.Empty(_repo.WarningIds());
    }

    [Theory]
    [InlineData(1, 9, false)] // few tests: a floor of 1 is fine
    [InlineData(1, 10, true)]
    [InlineData(9, 20, true)]
    [InlineData(10, 20, false)]
    public void A_floor_far_below_the_test_count_is_reported(int floor, int methods, bool reported)
    {
        TestMethods(methods);
        Ci($"      test-suites: |\n        CheeseTest.Tests {floor}\n");
        Assert.Equal(reported ? ["ci-test-floor:CheeseTest.Tests"] : [], _repo.WarningIds());
    }

    [Theory]
    [InlineData(false, "VelopackApp.Build().SetAutoApplyOnStartup(false).Run();", false)]
    [InlineData(false, "Velopack.VelopackApp\n    .Build()\n    .Run();", false)]
    [InlineData(false, "CheeseUpdates.RunStartupHooks();", true)]
    [InlineData(false, "// VelopackApp.Build().Run() is missing", true)]
    [InlineData(true, "CheeseUpdates.RunStartupHooks();", false)]
    [InlineData(true, "VelopackApp.Build().Run();", false)]
    [InlineData(true, "Run();", true)]
    public void A_missing_startup_call_is_reported(bool aot, string main, bool reported)
    {
        _repo.Write("cheese.json", """{ "app": { "project": "src/CheeseTest", "id": "io.github.CheeseSolutions.CheeseTest" } }""");
        _repo.Write("src/CheeseTest/CheeseTest.csproj", $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><CheeseAppIcon>icon.svg</CheeseAppIcon>{(aot ? "<PublishAot>true</PublishAot>" : "")}</PropertyGroup>
              <ItemGroup><PackageReference Include="CheeseSolutions.Updater.Velopack" /></ItemGroup>
            </Project>
            """);
        _repo.Write("src/CheeseTest/Program.cs", main + "\n");
        Assert.Equal(reported ? ["startup-hooks"] : [], _repo.WarningIds());
    }

    [Fact]
    public void An_app_without_the_updater_needs_no_startup_call()
    {
        _repo.Write("cheese.json", """{ "app": { "project": "src/CheeseTest", "id": "io.github.CheeseSolutions.CheeseTest" } }""");
        _repo.Write("src/CheeseTest/Program.cs", "Run();\n");
        Assert.Empty(_repo.WarningIds());
    }
}
