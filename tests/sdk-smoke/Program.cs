using System.Reflection;
using CheeseSolutions.Platform;
using CheeseSolutions.Theme;
using CheeseSolutions.Updater;
using CheeseSmoke;
using Microsoft.Extensions.Logging;

// Velopack's startup hook through CheeseSolutions.Updater.Velopack, as in every app that updates itself: vpk pack checks for it.
CheeseUpdates.RunStartupHooks();

// The runtime packages under Native AOT: the log (CHEESESMOKE_HOME puts it in the script's folder) and the update mode,
// None here (not installed by Velopack) and NoticeOnly in a build with -p:CheeseUpdater=false.
var paths = AppPaths.For("CheeseSmoke");
using (var logs = AppLog.Create("CheeseSmoke", paths.Logs))
{
    var log = logs.CreateLogger("Smoke");
    Smoke.Started(log, Environment.Version.Major);
}
var mode = CheeseUpdates.Create(new UpdaterOptions(CheeseApp.Name, CheeseApp.Repository, CheeseApp.Version)).Mode;

// Prints the metadata the SDK set, the identity it generated (CheeseApp), the brand accent (CheeseSolutions.Theme) and the
// update mode: tools/sdk-smoke.sh compares them.
// UTF-8 on every OS: the copyright has a ©.
Console.OutputEncoding = System.Text.Encoding.UTF8;
var assembly = typeof(Smoke).Assembly;
Console.WriteLine(string.Join('|',
    assembly.GetCustomAttribute<AssemblyProductAttribute>()?.Product,
    assembly.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company,
    assembly.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright,
    CheeseApp.Name,
    CheeseApp.Id,
    CheeseApp.Repository,
    CheeseApp.Version,
    CheeseApp.Summary,
    CheeseApp.GenericName,
    CheeseApp.Categories,
    CheeseApp.Keywords,
    Environment.Version.Major,
    Tokens.Accent(SuiteAccent.Amber, PaletteVariant.Dark).ToHex(),
    mode));

internal static partial class Smoke
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Smoke test on .NET {Major}")]
    public static partial void Started(ILogger log, int major);
}
