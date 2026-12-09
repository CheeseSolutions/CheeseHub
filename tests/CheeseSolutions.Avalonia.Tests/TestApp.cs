using Avalonia;
using Avalonia.Headless;
using Avalonia.Themes.Fluent;

[assembly: AvaloniaTestApplication(typeof(CheeseSolutions.Avalonia.Tests.TestApp))]

namespace CheeseSolutions.Avalonia.Tests;

/// <summary>A bare application with Fluent, on the headless platform; each test gets a fresh one.</summary>
public sealed class TestApp : Application
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<TestApp>().UseHeadless(new AvaloniaHeadlessPlatformOptions());

    public override void Initialize() => Styles.Add(new FluentTheme());
}
