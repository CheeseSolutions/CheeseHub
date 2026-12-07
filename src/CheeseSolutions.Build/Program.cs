using System.Reflection;
using CheeseSolutions.Build;

// dotnet cheese <command>: see Cli.
if (args is ["--version"])
{
    Console.WriteLine(typeof(Cli).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0]);
    return 0;
}
return Cli.Run(args, new(Directory.GetCurrentDirectory(), Console.Out, Console.Error, new ProcessRunner(Console.Out), TimeProvider.System));
