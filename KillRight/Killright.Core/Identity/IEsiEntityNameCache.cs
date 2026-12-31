using Killright.Core.Scan;

namespace Killright.Core.Identity;


public interface IEsiEntityNameCache
{
    Task<IReadOnlyDictionary<long, string>> GetNamesAsync(IReadOnlyCollection<long> entityIds, CancellationToken cancellationToken = default);
    Task UpsertAsync(IReadOnlyCollection<EsiEntityName> names, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<long, string>> GetNamesAsync(
        IReadOnlyCollection<long> entityIds,
        IScanSession? session,
        CancellationToken cancellationToken = default)
    {
        return GetNamesAsync(entityIds, cancellationToken);
    }
}
