using Killright.Core.Scan;
using Killright.Core.Sde;
using Killright.Shared.Sde;

namespace Killright.Storage.Sde;

public interface ISdeReferenceDataStore : INpcCorporationReader, IReferenceDataReader
{
    bool IsNpcCorporation(long corporationId);

    Task<bool> HasReferenceDataAsync(
        CancellationToken cancellationToken = default);

    Task<SdeMetadata> GetMetadataAsync(
        CancellationToken cancellationToken = default);

    Task ReplaceTablesAsync(
        SdeReplacementData data,
        CancellationToken cancellationToken = default);

    Task RecordCheckAsync(
        DateTimeOffset attemptedUtc,
        string checkResult,
        bool succeeded,
        CancellationToken cancellationToken = default);
}
