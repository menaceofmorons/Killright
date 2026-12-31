using Killright.Core.Scan;
using Killright.Shared.Diagnostics;
using Killright.Storage.Database;

namespace Killright.Storage.Scan;

public sealed class ScanStore : IScanStore
{
    private readonly KillRightDatabase _database;

    public ScanStore(KillRightDatabase database)
    {
        ArgumentNullException.ThrowIfNull(database);
        _database = database;
    }

    public IScanSession OpenScanSession() => _database.OpenScanSession();

    public void Commit(
        IScanSession session,
        ScanWriteBatch batch,
        int qualificationFleetThreshold,
        DateTimeOffset cachedAtUtc,
        ScanTimings? timings = null,
        string? tag = null)
    {
        ScanWriter.Commit((ScanDatabaseSession)session, batch, qualificationFleetThreshold, cachedAtUtc, timings, tag);
    }
}
