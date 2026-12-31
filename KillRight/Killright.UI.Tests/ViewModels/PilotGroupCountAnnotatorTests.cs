using Killright.Shared;
using Killright.Core.Scan;
using Killright.Core.Models;
using Killright.Core.Engine;
using Killright.UI.ViewModels;
using Xunit;

namespace Killright.UI.Tests.ViewModels;

public sealed class PilotGroupCountAnnotatorTests
{
    private static readonly IReadOnlySet<long> NpcCorporationIds = new HashSet<long> { 1000001 };

    private static PilotRelationship Relationship(RelationshipLinkType linkType) =>
        new(1, 2, linkType, 50, 50, null, null, null);

    private static void Annotate(IReadOnlyList<PilotReportRow> rows)
    {
        var pilots = rows.Select(row => new Pilot
        {
            InputName = row.InputName,
            VerifyStatus = VerifyStatus.Partial,
            Corporation = row.CorporationId is { } corporationId ? new Corporation { CorporationId = corporationId, Name = "Test Corp" } : null,
            Alliance = row.AllianceId is { } allianceId ? new Alliance { AllianceId = allianceId, Name = "Test Alliance" } : null,
            FactionId = row.FactionId
        }).ToList();

        PilotGroupCountAnnotator.Annotate(rows, SameGroupCounter.Count(pilots, NpcCorporationIds));
    }

    [Fact]
    public void Annotate_DirectAndChainRelationships_FormatsAsDirectSlashChain()
    {
        var rows = new[]
        {
            new PilotReportRow
            {
                GroupRelationships = new[]
                {
                    Relationship(RelationshipLinkType.Direct),
                    Relationship(RelationshipLinkType.Direct),
                    Relationship(RelationshipLinkType.Direct),
                    Relationship(RelationshipLinkType.Chain)
                }
            }
        };

        Annotate(rows);

        Assert.Equal("3/1", rows[0].Group);
    }

    [Fact]
    public void Annotate_ZeroRelationshipsOnASide_ShowsDashPerZeroDisplayRule()
    {
        var rows = new[]
        {
            new PilotReportRow { GroupRelationships = new[] { Relationship(RelationshipLinkType.Chain) } }
        };

        Annotate(rows);

        Assert.Equal("-/1", rows[0].Group);
    }

    [Fact]
    public void Annotate_NoGroupRelationships_ShowsDashDash()
    {
        var rows = new[] { new PilotReportRow() };

        Annotate(rows);

        Assert.Equal("-/-", rows[0].Group);
    }

    [Fact]
    public void Annotate_TwoPilotsSameCorporation_AppendsCountToBoth()
    {
        var rows = new[]
        {
            new PilotReportRow { CorporationId = 2000001, Corporation = "Acme" },
            new PilotReportRow { CorporationId = 2000001, Corporation = "Acme" }
        };

        Annotate(rows);

        Assert.All(rows, row => Assert.Equal("Acme [2]", row.Corporation));
    }

    [Fact]
    public void Annotate_SinglePilotInCorporation_NoCountAppended()
    {
        var rows = new[] { new PilotReportRow { CorporationId = 2000001, Corporation = "Acme" } };

        Annotate(rows);

        Assert.Equal("Acme", rows[0].Corporation);
    }

    [Fact]
    public void Annotate_NullCorporationId_NeverCounted()
    {
        var rows = new[]
        {
            new PilotReportRow { CorporationId = null, Corporation = "unk" },
            new PilotReportRow { CorporationId = null, Corporation = "unk" }
        };

        Annotate(rows);

        Assert.All(rows, row => Assert.Equal("unk", row.Corporation));
    }

    [Fact]
    public void Annotate_NpcCorporationId_NeverCounted()
    {
        var rows = new[]
        {
            new PilotReportRow { CorporationId = 1000001, Corporation = "NPC Corp" },
            new PilotReportRow { CorporationId = 1000001, Corporation = "NPC Corp" }
        };

        Annotate(rows);

        Assert.All(rows, row => Assert.Equal("NPC Corp", row.Corporation));
    }

    [Fact]
    public void Annotate_NullAllianceId_NeverCounted()
    {
        var rows = new[]
        {
            new PilotReportRow { AllianceId = null, Alliance = "None" },
            new PilotReportRow { AllianceId = null, Alliance = "None" }
        };

        Annotate(rows);

        Assert.All(rows, row => Assert.Equal("None", row.Alliance));
    }

    [Fact]
    public void Annotate_ThreePilotsSameAlliance_AppendsCountOfThree()
    {
        var rows = new[]
        {
            new PilotReportRow { AllianceId = 99000001, Alliance = "Federation" },
            new PilotReportRow { AllianceId = 99000001, Alliance = "Federation" },
            new PilotReportRow { AllianceId = 99000001, Alliance = "Federation" }
        };

        Annotate(rows);

        Assert.All(rows, row => Assert.Equal("Federation [3]", row.Alliance));
    }

    [Fact]
    public void Annotate_TwoPilotsSameFaction_AppendsCountToBoth()
    {
        var rows = new[]
        {
            new PilotReportRow { FactionId = 500001 },
            new PilotReportRow { FactionId = 500001 },
            new PilotReportRow { FactionId = 500010 },
            new PilotReportRow()
        };

        Annotate(rows);

        Assert.Equal("Ca (2)", rows[0].FactionWarfare);
        Assert.Equal("Ca (2)", rows[1].FactionWarfare);
        Assert.Equal("Gu", rows[2].FactionWarfare);
        Assert.Equal("-", rows[3].FactionWarfare);
    }

    [Fact]
    public void Annotate_CalledAgainAfterRowsChange_RecomputesFactionCounts()
    {
        var rows = new List<PilotReportRow>
        {
            new() { FactionId = 500004 },
            new() { FactionId = 500004 },
            new() { FactionId = 500004 }
        };

        Annotate(rows);
        Assert.All(rows, row => Assert.Equal("Ga (3)", row.FactionWarfare));

        rows.RemoveAt(2);
        Annotate(rows);
        Assert.All(rows, row => Assert.Equal("Ga (2)", row.FactionWarfare));

        rows.RemoveAt(1);
        Annotate(rows);
        Assert.Equal("Ga", rows[0].FactionWarfare);
    }
}
