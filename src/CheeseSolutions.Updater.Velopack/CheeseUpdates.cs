using Velopack;

namespace CheeseSolutions.Updater;

/// <summary>The two calls an app makes: <see cref="RunStartupHooks"/> first thing in <c>Main</c>, <see cref="Create"/> once it runs.</summary>
public static class CheeseUpdates
{
    /// <summary>
    /// Velopack's install, update and uninstall hooks: they start the app with special arguments and exit here, so this
    /// runs first in <c>Main</c>. No apply on startup: Velopack's download folder is shared by every copy of a packId,
    /// stable and nightly alike, so a pending package of the other channel would be installed over this copy (seen
    /// 2026-12-08). Updates apply on "Restart now" or on exit. Apps that are not Native AOT write this call out in their
    /// own <c>Main</c> instead: <c>vpk pack</c> scans their main assembly for <c>VelopackApp.Build().Run()</c>.
    /// </summary>
    public static void RunStartupHooks() => VelopackApp.Build().SetAutoApplyOnStartup(false).Run();

    /// <summary>
    /// The service for this copy: the notice in builds the system updates (<c>-p:CheeseUpdater=false</c>), Velopack
    /// when Velopack installed it, otherwise none (dev builds, runs from a folder, hosts that did not call
    /// <see cref="RunStartupHooks"/>).
    /// </summary>
    public static IUpdateService Create(UpdaterOptions options, bool? nightlyBuilds = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (UpdaterOptions.IsSystemManagedBuild()) return new ReleaseNoticeService(options);
        // Without RunStartupHooks (tests, other hosts) Velopack has no locator and its UpdateManager throws.
        if (!Velopack.Locators.VelopackLocator.IsCurrentSet) return new NoUpdateService();
        var velopack = new VelopackUpdateService(options, nightlyBuilds);
        return velopack.Mode == UpdateMode.InApp ? velopack : new NoUpdateService();
    }
}
