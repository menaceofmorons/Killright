using Killright.Core.Esi;
using Killright.Core.Models;
using Killright.Shared;

namespace Killright.Core.Scan;

public sealed class IgnoreEntryValidator
{
    private readonly IEsiClient _esiClient;

    public IgnoreEntryValidator(IEsiClient esiClient)
    {
        ArgumentNullException.ThrowIfNull(esiClient);
        _esiClient = esiClient;
    }

    public async Task<EsiResolvedIdentity?> ValidateAsync(
        string name,
        IgnoreEntryType type,
        long? knownId = null,
        CancellationToken cancellationToken = default)
    {
        if (knownId is { } id)
            return new EsiResolvedIdentity { Id = id, Name = name };

        return await _esiClient.ResolveEntityByExactNameAsync(name, type, cancellationToken);
    }
}
