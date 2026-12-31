using Killright.Shared.Diagnostics;

namespace Killright.Core.Scan;

public sealed class ScanIntake
{
    public ScanIntake(
        Func<IReadOnlyList<string>, ScanTimings?, ScanContext, Task> runScan,
        IPostScanPurge purge,
        IIdleCheckpoint checkpoint,
        Action<Exception>? logFailure = null)
    {
        ArgumentNullException.ThrowIfNull(runScan);
        ArgumentNullException.ThrowIfNull(purge);
        ArgumentNullException.ThrowIfNull(checkpoint);

        Coordinator = new ScanCoordinator(
            runScan,
            () =>
            {
                purge.ScanStarted();
                checkpoint.ActivityStarted();
            },
            () =>
            {
                purge.ScanFinished();
                _ = purge.RunPostScanPassAsync();
                _ = checkpoint.ActivityFinished();
            },
            logFailure);
    }

    public ScanCoordinator Coordinator { get; }

    public Task Submit(string clipboardText, ScanTimings? timings = null)
    {
        ArgumentNullException.ThrowIfNull(clipboardText);

        IReadOnlyList<string> pilotNames;

        using (timings.Measure(ScanTimings.ScanLevel, "clipboard_parse"))
        {
            pilotNames = PilotListParser.ParseIfLikelyPilotList(clipboardText);
        }

        return pilotNames.Count == 0 ? Task.CompletedTask : Coordinator.Submit(pilotNames, timings);
    }
}
