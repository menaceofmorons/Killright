using Killright.Core.Models;

namespace Killright.Core.Scan;

public sealed record SameGroupCounts(int Alliance, int Corporation, int Faction)
{
    public static SameGroupCounts None { get; } = new(0, 0, 0);
}

public static class SameGroupCounter
{
    public static IReadOnlyList<SameGroupCounts> Count(IReadOnlyList<Pilot> pilots, IReadOnlySet<long> npcCorporationIds)
    {
        ArgumentNullException.ThrowIfNull(pilots);
        ArgumentNullException.ThrowIfNull(npcCorporationIds);

        long? PlayerCorporationId(Pilot pilot) =>
            pilot.Corporation?.CorporationId is { } corporationId && !npcCorporationIds.Contains(corporationId)
                ? corporationId
                : null;

        var alliances = CountByKey(pilots, pilot => pilot.Alliance?.AllianceId);
        var corporations = CountByKey(pilots, PlayerCorporationId);
        var factions = CountByKey(pilots, pilot => pilot.FactionId);

        return pilots
            .Select(pilot => new SameGroupCounts(
                CountOf(alliances, pilot.Alliance?.AllianceId),
                CountOf(corporations, PlayerCorporationId(pilot)),
                CountOf(factions, pilot.FactionId)))
            .ToList();
    }

    private static Dictionary<long, int> CountByKey(IReadOnlyList<Pilot> pilots, Func<Pilot, long?> key) =>
        pilots
            .Select(key)
            .Where(id => id is not null)
            .GroupBy(id => id!.Value)
            .ToDictionary(group => group.Key, group => group.Count());

    private static int CountOf(Dictionary<long, int> counts, long? id) =>
        id is { } value ? counts.GetValueOrDefault(value) : 0;
}
