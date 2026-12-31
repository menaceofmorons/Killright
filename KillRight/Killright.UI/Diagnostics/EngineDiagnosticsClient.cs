using System.Data;
using System.Text.Json;
using Killright.Core.Engine;
using Killright.UI.Resources;

namespace Killright.UI.Diagnostics;

public sealed class EngineDiagnosticsClient
{
    private readonly IKillrightEngineRuntime _runtime;
    private readonly IEngineInputReader _inputReader;

    public EngineDiagnosticsClient(IKillrightEngineRuntime runtime, IEngineInputReader inputReader)
    {
        _runtime = runtime;
        _inputReader = inputReader;
    }

    public async Task<GroupDetectionDiagnosticsResult> DiagnoseGroupDetectionAsync(
        IReadOnlyList<long> scannedCharacterIds,
        CancellationToken cancellationToken = default)
    {
        if (scannedCharacterIds.Count == 0)
            return GroupDetectionDiagnosticsResult.Empty;

        var groupInputs = await _inputReader.ReadGroupInputsAsync(scannedCharacterIds, null, cancellationToken);

        if (groupInputs.Inputs is null)
            return GroupDetectionDiagnosticsResult.Empty;

        var request = new DiagnosticsRequest(scannedCharacterIds[0], scannedCharacterIds, null, groupInputs.Inputs);
        var requestJson = JsonSerializer.Serialize(request);
        var responseJson = await _runtime.DiagnoseGroupDetectionAsync(requestJson, cancellationToken);
        var envelope = JsonSerializer.Deserialize<GroupDetectionDiagnosticsEnvelope>(responseJson);

        if (!string.IsNullOrWhiteSpace(envelope?.failure) || envelope?.diagnostics is null)
            return GroupDetectionDiagnosticsResult.Empty;

        return new GroupDetectionDiagnosticsResult(
            BuildDirectRelationshipsTable(envelope.diagnostics.direct_relationships),
            BuildChainsTable(envelope.diagnostics.chains),
            BuildHubsTable(envelope.diagnostics.hubs),
            envelope.diagnostics.direct_analysis_duration_ms,
            envelope.diagnostics.chain_analysis_duration_ms);
    }

    public async Task<DataTable> DiagnoseThreatAsync(
        long characterId,
        CancellationToken cancellationToken = default)
    {
        var table = new DataTable();
        table.Columns.Add(UiText.DeveloperDiagnosticComponent, typeof(string));
        table.Columns.Add(UiText.DeveloperDiagnosticValue, typeof(string));

        var pilotInputs = (await _inputReader.ReadPilotInputsAsync([characterId], null, cancellationToken)).Single();

        if (pilotInputs.Inputs is null)
        {
            table.Rows.Add(UiText.DeveloperDiagnosticFailure, pilotInputs.FailureReason ?? UiText.DeveloperDiagnosticNoResponse);
            return table;
        }

        var request = new DiagnosticsRequest(characterId, null, pilotInputs.Inputs, null);
        var requestJson = JsonSerializer.Serialize(request);
        var responseJson = await _runtime.DiagnoseThreatAsync(requestJson, cancellationToken);
        var envelope = JsonSerializer.Deserialize<ThreatDiagnosticsEnvelope>(responseJson);

        if (!string.IsNullOrWhiteSpace(envelope?.failure) || envelope?.diagnostics is null)
        {
            table.Rows.Add(UiText.DeveloperDiagnosticFailure, envelope?.failure ?? UiText.DeveloperDiagnosticNoResponse);
            return table;
        }

        var diagnostics = envelope.diagnostics;
        table.Rows.Add(UiText.DeveloperDiagnosticHistoricalCapability, diagnostics.historical_capability.ToString());
        table.Rows.Add(UiText.DeveloperDiagnosticSurvivability, diagnostics.survivability.ToString());
        table.Rows.Add(UiText.DeveloperDiagnosticLossQuality, diagnostics.loss_quality.ToString());
        table.Rows.Add(UiText.DeveloperDiagnosticRecentActivityModifier, diagnostics.recent_activity_modifier.ToString("0.###"));
        table.Rows.Add(UiText.DeveloperDiagnosticSecurityModifier, diagnostics.security_modifier.ToString());
        table.Rows.Add(UiText.DeveloperDiagnosticScore, diagnostics.score.ToString());
        table.Rows.Add(UiText.DeveloperDiagnosticCoverageStartPresent, diagnostics.coverage_start_present.ToString());
        table.Rows.Add(UiText.DeveloperDiagnosticObservedDays, diagnostics.observed_days.ToString("0.###"));
        table.Rows.Add(UiText.DeveloperDiagnosticCountedKills, diagnostics.counted_kills.ToString());
        table.Rows.Add(UiText.DeveloperDiagnosticDailyRate, diagnostics.daily_rate.ToString("0.###"));
        table.Rows.Add(UiText.DeveloperDiagnosticGateRule, diagnostics.gate_rule);
        table.Rows.Add(UiText.DeveloperDiagnosticGateCap, diagnostics.gate_cap?.ToString() ?? UiText.PlaceholderDash);
        table.Rows.Add(UiText.DeveloperDiagnosticFloorApplied, diagnostics.floor_applied.ToString());

        return table;
    }

    private static DataTable BuildDirectRelationshipsTable(List<DirectRelationshipDiagnosticPayload> rows)
    {
        var table = new DataTable();
        table.Columns.Add(UiText.DeveloperDiagnosticPilotA, typeof(long));
        table.Columns.Add(UiText.DeveloperDiagnosticPilotB, typeof(long));
        table.Columns.Add(UiText.DeveloperDiagnosticQualifies, typeof(bool));
        table.Columns.Add(UiText.DeveloperDiagnosticGatedByCurrentMembership, typeof(bool));
        table.Columns.Add(UiText.DeveloperDiagnosticAfterSplitBranch, typeof(string));
        table.Columns.Add(UiText.DeveloperDiagnosticCountedSharedKills, typeof(long));
        table.Columns.Add(UiText.DeveloperDiagnosticSplitBonusApplied, typeof(bool));
        table.Columns.Add(UiText.DeveloperDiagnosticGangQuality, typeof(string));
        table.Columns.Add(UiText.DeveloperDiagnosticSampleFactor, typeof(string));
        table.Columns.Add(UiText.DeveloperDiagnosticStrength, typeof(string));
        table.Columns.Add(UiText.DeveloperDiagnosticConfidence, typeof(string));
        table.Columns.Add(UiText.DeveloperDiagnosticLastCountedKillTimeUtc, typeof(string));
        table.Columns.Add(UiText.DeveloperDiagnosticContributingKillmails, typeof(string));

        foreach (var row in rows)
        {
            table.Rows.Add(
                row.pilot_a_character_id,
                row.pilot_b_character_id,
                row.qualifies,
                row.gated_by_current_membership,
                row.after_split_branch,
                row.counted_shared_kills,
                row.split_bonus_applied,
                row.gang_quality?.ToString("0.##") ?? string.Empty,
                row.sample_factor?.ToString("0.##") ?? string.Empty,
                row.strength?.ToString() ?? string.Empty,
                row.confidence?.ToString() ?? string.Empty,
                row.last_counted_kill_time_utc ?? string.Empty,
                string.Join(UiText.DeveloperDiagnosticKillmailSeparator, row.contributing_killmails.Select(killmail =>
                    UiText.FormatDiagnosticKillmail(
                        killmail.killmail_id,
                        killmail.kill_time_utc,
                        killmail.is_same_corporation_or_alliance,
                        killmail.unique_attacker_count))));
        }

        return table;
    }

    private static DataTable BuildChainsTable(List<ChainedRelationshipDiagnosticPayload> rows)
    {
        var table = new DataTable();
        table.Columns.Add(UiText.DeveloperDiagnosticPilotA, typeof(long));
        table.Columns.Add(UiText.DeveloperDiagnosticPilotC, typeof(long));
        table.Columns.Add(UiText.DeveloperDiagnosticIntermediaryPilot, typeof(long));
        table.Columns.Add(UiText.DeveloperDiagnosticIntermediaryInScan, typeof(bool));
        table.Columns.Add(UiText.DeveloperDiagnosticLinkAbCountedSharedKills, typeof(long));
        table.Columns.Add(UiText.DeveloperDiagnosticLinkAbStrength, typeof(int));
        table.Columns.Add(UiText.DeveloperDiagnosticLinkAbConfidence, typeof(int));
        table.Columns.Add(UiText.DeveloperDiagnosticLinkCbCountedSharedKills, typeof(long));
        table.Columns.Add(UiText.DeveloperDiagnosticLinkCbStrength, typeof(int));
        table.Columns.Add(UiText.DeveloperDiagnosticLinkCbConfidence, typeof(int));
        table.Columns.Add(UiText.DeveloperDiagnosticChainAgeDays, typeof(string));
        table.Columns.Add(UiText.DeveloperDiagnosticChainStrengthForThisIntermediary, typeof(int));
        table.Columns.Add(UiText.DeveloperDiagnosticIsStrongestIntermediaryForPair, typeof(bool));
        table.Columns.Add(UiText.DeveloperDiagnosticPairDistinctIntermediaryCount, typeof(long));
        table.Columns.Add(UiText.DeveloperDiagnosticPairIntermediaryBonus, typeof(int));
        table.Columns.Add(UiText.DeveloperDiagnosticPairChainConfidence, typeof(int));

        foreach (var row in rows)
        {
            table.Rows.Add(
                row.pilot_a_character_id,
                row.pilot_c_character_id,
                row.intermediary_pilot_character_id,
                row.intermediary_in_scan,
                row.link_ab_counted_shared_kills,
                row.link_ab_strength,
                row.link_ab_confidence,
                row.link_cb_counted_shared_kills,
                row.link_cb_strength,
                row.link_cb_confidence,
                row.chain_age_days.ToString("0.##"),
                row.chain_strength_for_this_intermediary,
                row.is_strongest_intermediary_for_pair,
                row.pair_distinct_intermediary_count,
                row.pair_intermediary_bonus,
                row.pair_chain_confidence);
        }

        return table;
    }

    private static DataTable BuildHubsTable(List<IntermediaryHubSummaryPayload> rows)
    {
        var table = new DataTable();
        table.Columns.Add(UiText.DeveloperDiagnosticIntermediaryPilot, typeof(long));
        table.Columns.Add(UiText.DeveloperDiagnosticIntermediaryInScan, typeof(bool));
        table.Columns.Add(UiText.DeveloperDiagnosticScannedPilotsLinkedCount, typeof(long));

        foreach (var row in rows)
        {
            table.Rows.Add(row.intermediary_pilot_character_id, row.intermediary_in_scan, row.scanned_pilots_linked_count);
        }

        return table;
    }

    private sealed record DiagnosticsRequest(
        long character_id,
        IReadOnlyList<long>? scanned_character_ids,
        EnginePilotInputs? pilot,
        EngineGroupInputs? group_inputs);

    private sealed class GroupDetectionDiagnosticsEnvelope
    {
        public long character_id { get; set; }
        public GroupDetectionDiagnosticsPayload? diagnostics { get; set; }
        public string? failure { get; set; }
    }

    private sealed class GroupDetectionDiagnosticsPayload
    {
        public List<DirectRelationshipDiagnosticPayload> direct_relationships { get; set; } = new();
        public List<ChainedRelationshipDiagnosticPayload> chains { get; set; } = new();
        public List<IntermediaryHubSummaryPayload> hubs { get; set; } = new();
        public long direct_analysis_duration_ms { get; set; }
        public long chain_analysis_duration_ms { get; set; }
    }

    private sealed class ContributingKillmailPayload
    {
        public long killmail_id { get; set; }
        public string kill_time_utc { get; set; } = string.Empty;
        public bool is_same_corporation_or_alliance { get; set; }
        public long unique_attacker_count { get; set; }
    }

    private sealed class DirectRelationshipDiagnosticPayload
    {
        public long pilot_a_character_id { get; set; }
        public long pilot_b_character_id { get; set; }
        public bool gated_by_current_membership { get; set; }
        public string after_split_branch { get; set; } = string.Empty;
        public List<ContributingKillmailPayload> contributing_killmails { get; set; } = new();
        public long counted_shared_kills { get; set; }
        public bool split_bonus_applied { get; set; }
        public bool qualifies { get; set; }
        public string? last_counted_kill_time_utc { get; set; }
        public double? gang_quality { get; set; }
        public double? sample_factor { get; set; }
        public int? strength { get; set; }
        public int? confidence { get; set; }
    }

    private sealed class ChainedRelationshipDiagnosticPayload
    {
        public long pilot_a_character_id { get; set; }
        public long pilot_c_character_id { get; set; }
        public long intermediary_pilot_character_id { get; set; }
        public bool intermediary_in_scan { get; set; }
        public long link_ab_counted_shared_kills { get; set; }
        public string link_ab_most_recent_in_window_kill_time_utc { get; set; } = string.Empty;
        public bool link_ab_split_bonus_applied { get; set; }
        public int link_ab_strength { get; set; }
        public int link_ab_confidence { get; set; }
        public long link_cb_counted_shared_kills { get; set; }
        public string link_cb_most_recent_in_window_kill_time_utc { get; set; } = string.Empty;
        public bool link_cb_split_bonus_applied { get; set; }
        public int link_cb_strength { get; set; }
        public int link_cb_confidence { get; set; }
        public double chain_age_days { get; set; }
        public int chain_strength_for_this_intermediary { get; set; }
        public bool is_strongest_intermediary_for_pair { get; set; }
        public long pair_distinct_intermediary_count { get; set; }
        public int pair_intermediary_bonus { get; set; }
        public int pair_chain_confidence { get; set; }
    }

    private sealed class IntermediaryHubSummaryPayload
    {
        public long intermediary_pilot_character_id { get; set; }
        public bool intermediary_in_scan { get; set; }
        public long scanned_pilots_linked_count { get; set; }
    }

    private sealed class ThreatDiagnosticsEnvelope
    {
        public long character_id { get; set; }
        public ThreatDiagnosticsPayload? diagnostics { get; set; }
        public string? failure { get; set; }
    }

    private sealed class ThreatDiagnosticsPayload
    {
        public int historical_capability { get; set; }
        public int survivability { get; set; }
        public int loss_quality { get; set; }
        public double recent_activity_modifier { get; set; }
        public int security_modifier { get; set; }
        public int score { get; set; }
        public bool coverage_start_present { get; set; }
        public double observed_days { get; set; }
        public long counted_kills { get; set; }
        public double daily_rate { get; set; }
        public string gate_rule { get; set; } = string.Empty;
        public int? gate_cap { get; set; }
        public bool floor_applied { get; set; }
    }
}

public sealed record GroupDetectionDiagnosticsResult(
    DataTable DirectRelationships,
    DataTable Chains,
    DataTable Hubs,
    long DirectAnalysisDurationMs,
    long ChainAnalysisDurationMs)
{
    public static GroupDetectionDiagnosticsResult Empty { get; } = new(
        new DataTable(), new DataTable(), new DataTable(), 0, 0);
}
