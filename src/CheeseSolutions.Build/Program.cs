using System.Reflection;
using CheeseSolutions.Build.Changes;
using CheeseSolutions.Build.Doctor;
using CheeseSolutions.Build.Publish;

// dotnet cheese <command>. Usage errors exit 2.
var usage = $"""
    usage: cheese doctor [<repo>] [--format text|md] [--strict]
    {ChangesCommand.Usage}
    {PublishCommand.Usage}
           cheese --version

    doctor   Checks an app repo (default: the current folder) against the CheeseHub standards.
             Warn mode: exits 0 whatever it finds; --strict exits 1 when anything is not excepted in cheese.json.
    {ChangesCommand.Help}
    {PublishCommand.Help}

    The commands other than doctor run in the repo root (the current folder).
    """;

if (args is ["--version"])
{
    Console.WriteLine(typeof(Report).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0]);
    return 0;
}
if (args is ["publish", .. var publishArgs])
{
    return new PublishCommand(Directory.GetCurrentDirectory(), Console.Out, Console.Error).Run(publishArgs);
}
if (args is ["changes", ..] or ["version", ..])
{
    return new ChangesCommand(Directory.GetCurrentDirectory(), Console.Out, Console.Error, TimeProvider.System).Run(args);
}
if (args is not ["doctor", .. var rest])
{
    Console.Error.WriteLine(usage);
    return args is [] or ["--help"] or ["-h"] ? 0 : 2;
}

string? path = null;
var format = "text";
var strict = false;
for (var i = 0; i < rest.Length; i++)
{
    switch (rest[i])
    {
        case "--strict":
            strict = true;
            break;
        case "--format" when i + 1 < rest.Length && rest[i + 1] is "text" or "md":
            format = rest[++i];
            break;
        case var a when !a.StartsWith('-') && path is null:
            path = a;
            break;
        default:
            Console.Error.WriteLine(usage);
            return 2;
    }
}

var root = Path.GetFullPath(path ?? Directory.GetCurrentDirectory());
if (!File.Exists(Path.Combine(root, "global.json")) && !Directory.Exists(Path.Combine(root, ".git")))
{
    Console.Error.WriteLine($"cheese doctor: {root} is not a repo root (no global.json or .git).");
    return 2;
}

var report = Report.For(new Repo(root));
Console.Write(format == "md" ? report.ToMarkdown() : report.ToText());
return strict && report.Warnings.Count > 0 ? 1 : 0;
