using System.Text.Json.Serialization;

namespace Killright.Core.Engine;

public sealed record ThreatDiagnosticsResult(ThreatDiagnostics? Diagnostics, string? FailureReason);

public sealed record ThreatDiagnostics
{
    [JsonPropertyName("historical_capability")]
    public int HistoricalCapability { get; init; }

    [JsonPropertyName("survivability")]
    public int Survivability { get; init; }

    [JsonPropertyName("loss_quality")]
    public int LossQuality { get; init; }

    [JsonPropertyName("recent_activity_modifier")]
    public double RecentActivityModifier { get; init; }

    [JsonPropertyName("security_modifier")]
    public int SecurityModifier { get; init; }

    [JsonPropertyName("score")]
    public int Score { get; init; }

    [JsonPropertyName("coverage_start_present")]
    public bool CoverageStartPresent { get; init; }

    [JsonPropertyName("observed_days")]
    public double ObservedDays { get; init; }

    [JsonPropertyName("counted_kills")]
    public long CountedKills { get; init; }

    [JsonPropertyName("daily_rate")]
    public double DailyRate { get; init; }

    [JsonPropertyName("gate_rule")]
    public string GateRule { get; init; } = string.Empty;

    [JsonPropertyName("gate_cap")]
    public int? GateCap { get; init; }

    [JsonPropertyName("floor_applied")]
    public bool FloorApplied { get; init; }
}

public sealed record GroupDetectionDiagnostics
{
    [JsonPropertyName("direct_relationships")]
    public IReadOnlyList<DirectRelationshipDiagnostic> DirectRelationships { get; init; } = [];

    [JsonPropertyName("chains")]
    public IReadOnlyList<ChainedRelationshipDiagnostic> Chains { get; init; } = [];

    [JsonPropertyName("hubs")]
    public IReadOnlyList<IntermediaryHubSummary> Hubs { get; init; } = [];

    [JsonPropertyName("direct_analysis_duration_ms")]
    public long DirectAnalysisDurationMs { get; init; }

    [JsonPropertyName("chain_analysis_duration_ms")]
    public long ChainAnalysisDurationMs { get; init; }
}

public sealed record ContributingKillmailDiagnostic
{
    [JsonPropertyName("killmail_id")]
    public long KillmailId { get; init; }

    [JsonPropertyName("kill_time_utc")]
    public string KillTimeUtc { get; init; } = string.Empty;

    [JsonPropertyName("is_same_corporation_or_alliance")]
    public bool IsSameCorporationOrAlliance { get; init; }

    [JsonPropertyName("unique_attacker_count")]
    public long UniqueAttackerCount { get; init; }
}

public sealed record DirectRelationshipDiagnostic
{
    [JsonPropertyName("pilot_a_character_id")]
    public long PilotACharacterId { get; init; }

    [JsonPropertyName("pilot_b_character_id")]
    public long PilotBCharacterId { get; init; }

    [JsonPropertyName("gated_by_current_membership")]
    public bool GatedByCurrentMembership { get; init; }

    [JsonPropertyName("after_split_branch")]
    public string AfterSplitBranch { get; init; } = string.Empty;

    [JsonPropertyName("contributing_killmails")]
    public IReadOnlyList<ContributingKillmailDiagnostic> ContributingKillmails { get; init; } = [];

    [JsonPropertyName("counted_shared_kills")]
    public long CountedSharedKills { get; init; }

    [JsonPropertyName("split_bonus_applied")]
    public bool SplitBonusApplied { get; init; }

    [JsonPropertyName("qualifies")]
    public bool Qualifies { get; init; }

    [JsonPropertyName("last_counted_kill_time_utc")]
    public string? LastCountedKillTimeUtc { get; init; }

    [JsonPropertyName("gang_quality")]
    public double? GangQuality { get; init; }

    [JsonPropertyName("sample_factor")]
    public double? SampleFactor { get; init; }

    [JsonPropertyName("strength")]
    public int? Strength { get; init; }

    [JsonPropertyName("confidence")]
    public int? Confidence { get; init; }
}

public sealed record ChainedRelationshipDiagnostic
{
    [JsonPropertyName("pilot_a_character_id")]
    public long PilotACharacterId { get; init; }

    [JsonPropertyName("pilot_c_character_id")]
    public long PilotCCharacterId { get; init; }

    [JsonPropertyName("intermediary_pilot_character_id")]
    public long IntermediaryPilotCharacterId { get; init; }

    [JsonPropertyName("intermediary_in_scan")]
    public bool IntermediaryInScan { get; init; }

    [JsonPropertyName("link_ab_counted_shared_kills")]
    public long LinkAbCountedSharedKills { get; init; }

    [JsonPropertyName("link_ab_strength")]
    public int LinkAbStrength { get; init; }

    [JsonPropertyName("link_ab_confidence")]
    public int LinkAbConfidence { get; init; }

    [JsonPropertyName("link_cb_counted_shared_kills")]
    public long LinkCbCountedSharedKills { get; init; }

    [JsonPropertyName("link_cb_strength")]
    public int LinkCbStrength { get; init; }

    [JsonPropertyName("link_cb_confidence")]
    public int LinkCbConfidence { get; init; }

    [JsonPropertyName("chain_age_days")]
    public double ChainAgeDays { get; init; }

    [JsonPropertyName("chain_strength_for_this_intermediary")]
    public int ChainStrengthForThisIntermediary { get; init; }

    [JsonPropertyName("is_strongest_intermediary_for_pair")]
    public bool IsStrongestIntermediaryForPair { get; init; }

    [JsonPropertyName("pair_distinct_intermediary_count")]
    public long PairDistinctIntermediaryCount { get; init; }

    [JsonPropertyName("pair_intermediary_bonus")]
    public int PairIntermediaryBonus { get; init; }

    [JsonPropertyName("pair_chain_confidence")]
    public int PairChainConfidence { get; init; }
}

public sealed record IntermediaryHubSummary
{
    [JsonPropertyName("intermediary_pilot_character_id")]
    public long IntermediaryPilotCharacterId { get; init; }

    [JsonPropertyName("intermediary_in_scan")]
    public bool IntermediaryInScan { get; init; }

    [JsonPropertyName("scanned_pilots_linked_count")]
    public long ScannedPilotsLinkedCount { get; init; }
}
