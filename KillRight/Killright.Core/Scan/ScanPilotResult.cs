using Killright.Core.Engine;
using Killright.Core.Models;
using Killright.Core.Style;
using Killright.Shared.zKill;

namespace Killright.Core.Scan;

public sealed record ScanPilotResult
{
    public required Pilot Pilot { get; init; }

    public zKillActivity? Activity { get; init; }

    public zKillStatistics? Statistics { get; init; }

    public StyleClassification RecentStyle { get; init; } = StyleClassification.Unknown;

    public bool RecentIsPodder { get; init; }

    public int? ThreatScore { get; init; }

    public bool StatisticsCallFailed { get; init; }

    public bool RecentCallFailed { get; init; }

    public string? EngineFailureReason { get; init; }

    public PilotDerivedActivity? DerivedActivity { get; init; }

    public IReadOnlyList<PilotRelationship> GroupRelationships { get; init; } = Array.Empty<PilotRelationship>();

    public SameGroupCounts SameGroupCounts { get; init; } = SameGroupCounts.None;
}
