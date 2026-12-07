using System.Reflection;

// Velopack's startup hook, as in every app that updates itself: vpk pack checks for it.
Velopack.VelopackApp.Build().Run();

// Prints the metadata the SDK set: tools/sdk-smoke.sh compares it.
// UTF-8 on every OS: the copyright has a ©.
Console.OutputEncoding = System.Text.Encoding.UTF8;
var assembly = typeof(Marker).Assembly;
Console.WriteLine(string.Join('|',
    assembly.GetCustomAttribute<AssemblyProductAttribute>()?.Product,
    assembly.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company,
    assembly.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright,
    Environment.Version.Major));

internal sealed class Marker;
