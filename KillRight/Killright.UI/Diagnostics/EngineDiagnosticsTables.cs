using System.Data;
using Killright.Core.Engine;
using Killright.UI.Resources;

namespace Killright.UI.Diagnostics;

public static class EngineDiagnosticsTables
{
    public static DataTable Threat(ThreatDiagnosticsResult result)
    {
        var table = new DataTable();
        table.Columns.Add(UiText.DeveloperDiagnosticComponent, typeof(string));
        table.Columns.Add(UiText.DeveloperDiagnosticValue, typeof(string));

        if (result.Diagnostics is not { } diagnostics)
        {
            table.Rows.Add(UiText.DeveloperDiagnosticFailure, result.FailureReason ?? UiText.DeveloperDiagnosticNoResponse);
            return table;
        }

        table.Rows.Add(UiText.DeveloperDiagnosticHistoricalCapability, diagnostics.HistoricalCapability.ToString());
        table.Rows.Add(UiText.DeveloperDiagnosticSurvivability, diagnostics.Survivability.ToString());
        table.Rows.Add(UiText.DeveloperDiagnosticLossQuality, diagnostics.LossQuality.ToString());
        table.Rows.Add(UiText.DeveloperDiagnosticRecentActivityModifier, diagnostics.RecentActivityModifier.ToString("0.###"));
        table.Rows.Add(UiText.DeveloperDiagnosticSecurityModifier, diagnostics.SecurityModifier.ToString());
        table.Rows.Add(UiText.DeveloperDiagnosticScore, diagnostics.Score.ToString());
        table.Rows.Add(UiText.DeveloperDiagnosticCoverageStartPresent, diagnostics.CoverageStartPresent.ToString());
        table.Rows.Add(UiText.DeveloperDiagnosticObservedDays, diagnostics.ObservedDays.ToString("0.###"));
        table.Rows.Add(UiText.DeveloperDiagnosticCountedKills, diagnostics.CountedKills.ToString());
        table.Rows.Add(UiText.DeveloperDiagnosticDailyRate, diagnostics.DailyRate.ToString("0.###"));
        table.Rows.Add(UiText.DeveloperDiagnosticGateRule, diagnostics.GateRule);
        table.Rows.Add(UiText.DeveloperDiagnosticGateCap, diagnostics.GateCap?.ToString() ?? UiText.PlaceholderDash);
        table.Rows.Add(UiText.DeveloperDiagnosticFloorApplied, diagnostics.FloorApplied.ToString());

        return table;
    }

    public static GroupDetectionDiagnosticsResult Group(GroupDetectionDiagnostics? diagnostics)
    {
        if (diagnostics is null)
            return GroupDetectionDiagnosticsResult.Empty;

        return new GroupDetectionDiagnosticsResult(
            BuildDirectRelationshipsTable(diagnostics.DirectRelationships),
            BuildChainsTable(diagnostics.Chains),
            BuildHubsTable(diagnostics.Hubs),
            diagnostics.DirectAnalysisDurationMs,
            diagnostics.ChainAnalysisDurationMs);
    }

    private static DataTable BuildDirectRelationshipsTable(IReadOnlyList<DirectRelationshipDiagnostic> rows)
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
                row.PilotACharacterId,
                row.PilotBCharacterId,
                row.Qualifies,
                row.GatedByCurrentMembership,
                row.AfterSplitBranch,
                row.CountedSharedKills,
                row.SplitBonusApplied,
                row.GangQuality?.ToString("0.##") ?? string.Empty,
                row.SampleFactor?.ToString("0.##") ?? string.Empty,
                row.Strength?.ToString() ?? string.Empty,
                row.Confidence?.ToString() ?? string.Empty,
                row.LastCountedKillTimeUtc ?? string.Empty,
                string.Join(UiText.DeveloperDiagnosticKillmailSeparator, row.ContributingKillmails.Select(killmail =>
                    UiText.FormatDiagnosticKillmail(
                        killmail.KillmailId,
                        killmail.KillTimeUtc,
                        killmail.IsSameCorporationOrAlliance,
                        killmail.UniqueAttackerCount))));
        }

        return table;
    }

    private static DataTable BuildChainsTable(IReadOnlyList<ChainedRelationshipDiagnostic> rows)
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
                row.PilotACharacterId,
                row.PilotCCharacterId,
                row.IntermediaryPilotCharacterId,
                row.IntermediaryInScan,
                row.LinkAbCountedSharedKills,
                row.LinkAbStrength,
                row.LinkAbConfidence,
                row.LinkCbCountedSharedKills,
                row.LinkCbStrength,
                row.LinkCbConfidence,
                row.ChainAgeDays.ToString("0.##"),
                row.ChainStrengthForThisIntermediary,
                row.IsStrongestIntermediaryForPair,
                row.PairDistinctIntermediaryCount,
                row.PairIntermediaryBonus,
                row.PairChainConfidence);
        }

        return table;
    }

    private static DataTable BuildHubsTable(IReadOnlyList<IntermediaryHubSummary> rows)
    {
        var table = new DataTable();
        table.Columns.Add(UiText.DeveloperDiagnosticIntermediaryPilot, typeof(long));
        table.Columns.Add(UiText.DeveloperDiagnosticIntermediaryInScan, typeof(bool));
        table.Columns.Add(UiText.DeveloperDiagnosticScannedPilotsLinkedCount, typeof(long));

        foreach (var row in rows)
        {
            table.Rows.Add(row.IntermediaryPilotCharacterId, row.IntermediaryInScan, row.ScannedPilotsLinkedCount);
        }

        return table;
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
