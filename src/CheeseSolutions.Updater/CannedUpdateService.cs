namespace CheeseSolutions.Updater;

/// <summary>
/// An update source that answers from memory (P8): for snapshot runs (a banner to capture, no network) and tests.
/// It records what was asked of it in <see cref="Calls"/>: <c>check</c>, <c>download &lt;version&gt;</c>,
/// <c>restart &lt;version&gt;</c>, <c>on-exit &lt;version&gt;</c>.
/// </summary>
public sealed class CannedUpdateService(UpdateMode mode = UpdateMode.InApp, AvailableUpdate? latest = null) : IUpdateService
{
    private readonly List<string> _calls = [];

    public UpdateMode Mode => mode;

    public string? HowToUpdate { get; init; }

    /// <summary>What a check finds; null: up to date.</summary>
    public AvailableUpdate? Latest { get; set; } = latest;

    public Exception? CheckFails { get; set; }

    public Exception? DownloadFails { get; set; }

    /// <summary>Thrown by <see cref="ApplyAndRestart"/>.</summary>
    public Exception? ApplyFails { get; set; }

    /// <summary>A download reports this percentage, then waits until it is cancelled (a "downloading" snapshot).</summary>
    public int? StallDownloadAt { get; init; }

    /// <summary>What was asked, in order (a copy).</summary>
    public IReadOnlyList<string> Calls
    {
        get
        {
            lock (_calls)
            {
                return [.. _calls];
            }
        }
    }

    public Task<AvailableUpdate?> CheckAsync(CancellationToken ct = default)
    {
        Record("check");
        return CheckFails is { } e ? Task.FromException<AvailableUpdate?>(e) : Task.FromResult(Latest);
    }

    public Task DownloadAsync(AvailableUpdate update, Action<int> progress, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(update);
        ArgumentNullException.ThrowIfNull(progress);
        Record("download " + update.Version);
        if (DownloadFails is { } e)
        {
            return Task.FromException(e);
        }
        if (StallDownloadAt is { } stall)
        {
            progress(stall);
            return Task.Delay(Timeout.Infinite, ct);
        }
        progress(50);
        progress(100);
        return Task.CompletedTask;
    }

    public void ApplyAndRestart(AvailableUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);
        if (ApplyFails is { } e)
        {
            throw e;
        }
        Record("restart " + update.Version);
    }

    public void ApplyOnExit(AvailableUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);
        Record("on-exit " + update.Version);
    }

    private void Record(string call)
    {
        lock (_calls)
        {
            _calls.Add(call);
        }
    }
}
