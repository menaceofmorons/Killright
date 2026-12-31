using System.Data.Common;
using Killright.Core.Identity;
using Killright.Core.Killmails;
using Killright.Core.Sde;
using Killright.Core.zKill;
using Killright.Shared.Sde;

namespace Killright.Core.InfoSheet;

public sealed class InfoSheetReader : IReferenceNameReader
{
    private readonly IPilotIdentityCache _identities;
    private readonly IzKillStatisticsCache _statistics;
    private readonly IReferenceDataReader _reference;
    private readonly IzKillClient _client;
    private readonly PilotLastActivityResolver _lastActivity;
    private readonly Action<string>? _log;

    public InfoSheetReader(
        IPilotIdentityCache identities,
        IzKillStatisticsCache statistics,
        IReferenceDataReader reference,
        IzKillClient client,
        IPilotLastKillmailCache lastKillmails,
        IRecentKillmailCache recentKillmails,
        Func<DateTimeOffset>? utcNow = null,
        Action<string>? log = null)
    {
        ArgumentNullException.ThrowIfNull(identities);
        ArgumentNullException.ThrowIfNull(statistics);
        ArgumentNullException.ThrowIfNull(reference);
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(lastKillmails);
        ArgumentNullException.ThrowIfNull(recentKillmails);
        _identities = identities;
        _statistics = statistics;
        _reference = reference;
        _client = client;
        _log = log;
        _lastActivity = new PilotLastActivityResolver(client, lastKillmails, recentKillmails, utcNow);
    }

    public long ZKillRequestCount => _client.RequestCount;

    public Task<DateOnly?> LoadBirthdayAsync(string inputName, CancellationToken cancellationToken = default)
    {
        return _identities.GetBirthdayAsync(inputName, cancellationToken);
    }

    public async Task<InfoSheetTotals?> LoadTotalsAsync(long characterId, CancellationToken cancellationToken = default)
    {
        var statistics = await _statistics.GetAsync(characterId, TimeSpan.MaxValue, cancellationToken);

        return statistics is null
            ? null
            : new InfoSheetTotals(statistics.shipsDestroyed, statistics.soloKills, statistics.shipsLost);
    }

    public Task<PilotLastActivityResolution> LoadLastActivityAsync(long characterId, CancellationToken cancellationToken = default)
    {
        return _lastActivity.ResolveAsync(characterId, cancellationToken);
    }

    public string? GetTypeName(long typeId) => _reference.GetTypeName(typeId);

    public string? GetSolarSystemName(long systemId) => _reference.GetSolarSystemName(systemId);

    public string? GetFactionName(long factionId) => _reference.GetFactionName(factionId);

    public bool IsShipClassificationLoaded()
    {
        try
        {
            return _reference.HasShipClassification();
        }
        catch (DbException exception)
        {
            _log?.Invoke($"ship classification state could not be read: {exception.Message}");
            return false;
        }
    }

    public IReadOnlyList<SdeShip>? ReadShips()
    {
        try
        {
            return _reference.GetShips();
        }
        catch (DbException exception)
        {
            _log?.Invoke($"ship list could not be read: {exception.Message}");
            return null;
        }
    }
}
