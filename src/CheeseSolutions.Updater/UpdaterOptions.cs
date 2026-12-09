using System.Reflection;

namespace CheeseSolutions.Updater;

/// <summary>Who the app is, for the updater.</summary>
/// <param name="AppName">The product name (<c>CheeseGit</c>): messages, User-Agent, the <c>&lt;APPNAME&gt;_UPDATE_SOURCE</c> variable.</param>
/// <param name="Repository">The GitHub repository with the releases, <c>owner/name</c>.</param>
/// <param name="CurrentVersion">The running version (<c>1.2.3</c> or <c>1.2.3-nightly.20261209</c>).</param>
public sealed record UpdaterOptions(string AppName, string Repository, string CurrentVersion)
{
    /// <summary>What the notice says for package-manager installs; null: the app's default text.</summary>
    public string? HowToUpdate { get; init; }

    public string RepositoryUrl => "https://github.com/" + Repository;

    public string LatestReleaseApi => $"https://api.github.com/repos/{Repository}/releases/latest";

    public string ReleasePage(string version) => $"{RepositoryUrl}/releases/tag/v{version.TrimStart('v', 'V')}";

    public string ReleasesPage => RepositoryUrl + "/releases";

    /// <summary>
    /// <c>&lt;APPNAME&gt;_UPDATE_SOURCE</c>: a folder or URL with vpk's output (releases.&lt;channel&gt;.json and the
    /// packages) instead of the GitHub releases, to try an update before publishing it.
    /// </summary>
    public string? SourceOverride =>
        Environment.GetEnvironmentVariable(AppName.ToUpperInvariant() + "_UPDATE_SOURCE") is { Length: > 0 } source ? source : null;

    /// <summary>
    /// True in builds the system's package manager updates: <c>-p:CheeseUpdater=false</c> (cheese.json
    /// <c>distroProperties</c>) makes CheeseSolutions.Sdk stamp <c>[assembly: AssemblyMetadata("CheeseUpdater", "false")]</c>
    /// into the app. Such a build only gets the notice, never Velopack.
    /// </summary>
    public static bool IsSystemManagedBuild(Assembly? app = null) =>
        (app ?? Assembly.GetEntryAssembly())?.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Any(a => a.Key == "CheeseUpdater" && string.Equals(a.Value, "false", StringComparison.OrdinalIgnoreCase)) == true;
}
