namespace CheeseSolutions.Platform;

/// <summary>What <see cref="FolderMove.MoveOnce"/> did. <see cref="Folder"/> is the folder to use for this run.</summary>
/// <param name="Folder">The new folder, or the old one when the move failed.</param>
/// <param name="Moved">The old folder's contents are now in the new one.</param>
/// <param name="Note">A line for the log; null when there was nothing to move.</param>
public sealed record FolderMoveResult(string Folder, bool Moved, string? Note);

/// <summary>
/// The one migration the suite does (config-paths.md): when the new folder does not exist and an old one does, move it
/// once. A failure leaves everything where it was.
/// </summary>
public static class FolderMove
{
    /// <summary>
    /// Moves <paramref name="entries"/> (file or folder names; null: everything) of <paramref name="from"/> into
    /// <paramref name="to"/> through a staging folder next to <paramref name="to"/>. Nothing happens when
    /// <paramref name="to"/> exists or nothing is there to move. Name the entries when the old folder holds more than
    /// the app's files (on Windows, <c>%LOCALAPPDATA%\&lt;packId&gt;</c> is also Velopack's install folder).
    /// The old folder is deleted when it is left empty.
    /// </summary>
    public static FolderMoveResult MoveOnce(string from, string to, IReadOnlyCollection<string>? entries = null)
    {
        if (Directory.Exists(to) || !Directory.Exists(from)) return new FolderMoveResult(to, false, null);
        var sources = (entries ?? Directory.EnumerateFileSystemEntries(from).Select(Path.GetFileName).OfType<string>().ToList())
            .Select(e => Path.Combine(from, e))
            .Where(p => File.Exists(p) || Directory.Exists(p))
            .ToList();
        if (sources.Count == 0) return new FolderMoveResult(to, false, null);

        var staging = Path.TrimEndingDirectorySeparator(to) + ".moving";
        var moved = new List<(string From, string To)>();
        try
        {
            if (Directory.Exists(staging)) Directory.Delete(staging, recursive: true);
            Directory.CreateDirectory(staging);
            foreach (var source in sources)
            {
                var target = Path.Combine(staging, Path.GetFileName(source));
                if (Directory.Exists(source)) Directory.Move(source, target);
                else File.Move(source, target);
                moved.Add((source, target));
            }
            Directory.CreateDirectory(Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(to))!);
            Directory.Move(staging, to);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            foreach (var (source, target) in moved)
            {
                if (Directory.Exists(target)) Directory.Move(target, source);
                else File.Move(target, source);
            }
            try
            {
                Directory.Delete(staging);
            }
            catch (IOException)
            {
                // Left behind empty: harmless, and replaced by the next attempt.
            }
            return new FolderMoveResult(from, false, $"Could not move {from} to {to} ({ex.Message}); using it where it is");
        }
        try
        {
            if (!Directory.EnumerateFileSystemEntries(from).Any()) Directory.Delete(from);
        }
        catch (IOException)
        {
            // Something else holds it: an empty folder is harmless.
        }
        return new FolderMoveResult(to, true, $"Moved {from} to {to}");
    }
}
