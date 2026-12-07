namespace CheeseSolutions.Build.Publish;

/// <summary>
/// <c>cheese publish</c> (ADR 0014): <c>dotnet publish</c> of the app project (cheese.json <c>app.project</c>) for one
/// RID, then the size budget. A failed publish, an exceeded budget or a problem in the manifest throws
/// <see cref="CommandException"/>.
/// </summary>
internal sealed class PublishCommand(string root, TextWriter output, IProcessRunner runner)
{
    public void Publish(string rid, string? versionText, string? outputFolder, bool distro)
    {
        var manifest = CheeseJson.LoadOrThrow(root);
        var publisher = new Publisher(runner, root, manifest);
        _ = publisher.Project; // no app.project: an error before anything is deleted
        var version = versionText is null ? null : Options.Version(versionText);

        string folder;
        if (outputFolder is not null)
        {
            folder = Path.GetFullPath(outputFolder, root);
        }
        else
        {
            // The default folder is emptied: leftovers would be measured with the new files.
            folder = Path.Combine(root, "artifacts", "publish", distro ? rid + "-distro" : rid);
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }

        Publisher.Report(publisher.Publish(rid, folder, version, distro), output);
        output.WriteLine($"output: {folder}");
    }
}
