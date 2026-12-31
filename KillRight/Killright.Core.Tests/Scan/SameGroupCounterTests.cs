using Killright.Core.Models;
using Killright.Core.Scan;
using Killright.Shared;
using Xunit;

namespace Killright.Core.Tests.Scan;

public sealed class SameGroupCounterTests
{
    private const long NpcCorporation = 1000001;
    private static readonly IReadOnlySet<long> NpcCorporationIds = new HashSet<long> { NpcCorporation };

    [Fact]
    public void Count_SharedCorporationAllianceAndFaction_CountsEveryMember()
    {
        var counts = SameGroupCounter.Count(
            [Pilot(98000001, 99000001, 500004), Pilot(98000001, 99000001, 500004), Pilot(98000002, null, null)],
            NpcCorporationIds);

        Assert.Equal(new SameGroupCounts(2, 2, 2), counts[0]);
        Assert.Equal(new SameGroupCounts(2, 2, 2), counts[1]);
        Assert.Equal(new SameGroupCounts(0, 1, 0), counts[2]);
    }

    [Fact]
    public void Count_NpcCorporation_IsNotCounted()
    {
        var counts = SameGroupCounter.Count(
            [Pilot(NpcCorporation, null, null), Pilot(NpcCorporation, null, null)],
            NpcCorporationIds);

        Assert.All(counts, count => Assert.Equal(0, count.Corporation));
    }

    [Fact]
    public void Count_CorporationAndAllianceWithoutAResolvedName_AreNotCounted()
    {
        var unnamed = new Pilot
        {
            InputName = "Lukas Naarii",
            VerifyStatus = VerifyStatus.Partial,
            CorporationId = 98000001,
            AllianceId = 99000001
        };

        var counts = SameGroupCounter.Count([unnamed, unnamed], NpcCorporationIds);

        Assert.All(counts, count => Assert.Equal(SameGroupCounts.None, count));
    }

    private static Pilot Pilot(long corporationId, long? allianceId, long? factionId) => new()
    {
        InputName = "T'ral Vsengne",
        VerifyStatus = VerifyStatus.Partial,
        Corporation = new Corporation { CorporationId = corporationId, Name = "Test Corp" },
        Alliance = allianceId is { } id ? new Alliance { AllianceId = id, Name = "Test Alliance" } : null,
        FactionId = factionId
    };
}
