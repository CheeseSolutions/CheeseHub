namespace CheeseSolutions.Platform;

/// <summary>
/// An app's folders (CheeseHub docs/standards/config-paths.md). Nothing is created here: call
/// <see cref="Directory.CreateDirectory(string)"/> before writing.
/// </summary>
/// <param name="Config">Settings and small state.</param>
/// <param name="Data">Databases, libraries, content the app manages.</param>
/// <param name="Cache">Safe to delete.</param>
/// <param name="Logs">The rolling log files (<see cref="AppLog"/>).</param>
public sealed record AppPaths(string Config, string Data, string Cache, string Logs)
{
    /// <summary>Moves every app's folders: <c>$CHEESEHUB_HOME/{config,data,cache}/&lt;App&gt;</c>.</summary>
    public const string SuiteHomeVariable = "CHEESEHUB_HOME";

    /// <summary>
    /// The folders of <paramref name="appName"/> (the product name, exact casing: <c>CheeseGit</c>) on this machine.
    /// <c>&lt;APPNAME&gt;_HOME</c> (e.g. <c>CHEESEGIT_HOME</c>) moves this app's folders to <c>config/</c>,
    /// <c>data/</c> and <c>cache/</c> below it; <see cref="SuiteHomeVariable"/> moves every app's.
    /// </summary>
    public static AppPaths For(string appName) => For(appName, HostEnvironment.Current);

    /// <summary>
    /// True when <c>&lt;APPNAME&gt;_HOME</c> or <see cref="SuiteHomeVariable"/> moves the folders (a test run, a portable
    /// setup). A one-time move of an earlier folder (<see cref="FolderMove"/>) MUST then be skipped: the earlier folder
    /// is the user's real one, not this run's.
    /// </summary>
    public static bool IsRedirected(string appName) => IsRedirected(appName, HostEnvironment.Current);

    internal static bool IsRedirected(string appName, HostEnvironment host)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(appName);
        return Absolute(host.Get(HomeVariable(appName))) is not null || Absolute(host.Get(SuiteHomeVariable)) is not null;
    }

    /// <summary>The name of the variable that moves one app's folders: <c>CHEESEGIT_HOME</c>.</summary>
    public static string HomeVariable(string appName) => appName.ToUpperInvariant() + "_HOME";

    internal static AppPaths For(string appName, HostEnvironment host)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(appName);
        if (Absolute(host.Get(HomeVariable(appName))) is { } appHome) return Under(appHome, null);
        if (Absolute(host.Get(SuiteHomeVariable)) is { } suiteHome) return Under(suiteHome, appName);

        const string Suite = "CheeseHub";
        var home = host.UserHome;
        switch (host.Os)
        {
            case HostOs.Windows:
                {
                    var data = Path.Combine(host.LocalAppData, Suite, appName);
                    return new AppPaths(
                        Path.Combine(host.RoamingAppData, Suite, appName),
                        data,
                        Path.Combine(data, "Cache"),
                        Path.Combine(data, "logs"));
                }
            case HostOs.MacOS:
                {
                    // .NET's ApplicationData is ~/.config on macOS: the Apple folders are built by hand.
                    var support = Path.Combine(home, "Library", "Application Support", Suite, appName);
                    return new AppPaths(
                        support,
                        Path.Combine(support, "Data"),
                        Path.Combine(home, "Library", "Caches", Suite, appName),
                        Path.Combine(home, "Library", "Logs", Suite, appName));
                }
            default:
                {
                    var data = Path.Combine(Xdg(host, "XDG_DATA_HOME", home, ".local", "share"), Suite, appName);
                    return new AppPaths(
                        Path.Combine(Xdg(host, "XDG_CONFIG_HOME", home, ".config"), Suite, appName),
                        data,
                        Path.Combine(Xdg(host, "XDG_CACHE_HOME", home, ".cache"), Suite, appName),
                        Path.Combine(data, "logs"));
                }
        }
    }

    private static AppPaths Under(string root, string? appName)
    {
        string Sub(string kind) => appName is null ? Path.Combine(root, kind) : Path.Combine(root, kind, appName);
        var data = Sub("data");
        return new AppPaths(Sub("config"), data, Sub("cache"), Path.Combine(data, "logs"));
    }

    // The XDG spec: a relative path in these variables is invalid and must be ignored.
    private static string Xdg(HostEnvironment host, string variable, string home, params string[] fallback) =>
        Absolute(host.Get(variable)) ?? Path.Combine([home, .. fallback]);

    private static string? Absolute(string? path) => path is { Length: > 0 } && Path.IsPathRooted(path) ? path : null;
}

internal enum HostOs
{
    Windows,
    MacOS,
    Linux,
}

/// <summary>What <see cref="AppPaths"/> reads from the machine; tests pass their own.</summary>
internal sealed record HostEnvironment(HostOs Os, Func<string, string?> Get, string UserHome, string RoamingAppData, string LocalAppData)
{
    public static HostEnvironment Current { get; } = new(
        OperatingSystem.IsWindows() ? HostOs.Windows : OperatingSystem.IsMacOS() ? HostOs.MacOS : HostOs.Linux,
        Environment.GetEnvironmentVariable,
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
}
