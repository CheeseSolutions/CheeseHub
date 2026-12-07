using CheeseSolutions.IconGen;

// CheeseSolutions.IconGen <icon.svg|icon.png> <out.ico|out.icns|out.png>...
// Run by CheeseSolutions.Sdk's CheeseGenerateIcons target. A .png output is 512 px.
if (args.Length < 2)
{
    await Console.Error.WriteLineAsync("usage: CheeseSolutions.IconGen <icon.svg|icon.png> <out.ico|out.icns|out.png>...").ConfigureAwait(false);
    return 2;
}

try
{
    using var source = IconSource.Load(args[0]);
    foreach (var target in args.Skip(1))
    {
        var bytes = IconWriter.Write(source, Path.GetExtension(target));
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(target))!);
        await File.WriteAllBytesAsync(target, bytes).ConfigureAwait(false);
    }
    return 0;
}
catch (IconException e)
{
    // MSBuild's canonical error format, so the build shows it as an error on the icon file.
    await Console.Error.WriteLineAsync($"{e.File}: error CHEESE0002: {e.Message}").ConfigureAwait(false);
    return 1;
}
