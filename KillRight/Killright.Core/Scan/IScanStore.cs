using Killright.Shared.Diagnostics;

namespace Killright.Core.Scan;

public interface IScanSession : IDisposable;

public interface IScanStore
{
    IScanSession OpenScanSession();

    void Commit(
        IScanSession session,
        ScanWriteBatch batch,
        int qualificationFleetThreshold,
        DateTimeOffset cachedAtUtc,
        ScanTimings? timings = null,
        string? tag = null);
}
