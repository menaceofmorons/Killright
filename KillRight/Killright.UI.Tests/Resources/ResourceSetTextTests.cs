using Killright.Core.Killmails;
using Killright.Shared.zKill;
using Killright.Storage.Killmails;
using Killright.UI.MenuModal;
using Killright.UI.Resources;
using Killright.Shared;
using Killright.UI.ViewModels;
using Xunit;

namespace Killright.UI.Tests.Resources;

public sealed class ResourceSetTextTests
{
    public static TheoryData<string, string> MovedStrings => new()
    {
        { UiText.MessageAppTitle, "KillRight" },
        { UiText.MessageDatabaseRefused, "The KillRight database could not be opened. Close any other program or KillRight window using it and start KillRight again." },
        { UiText.MessageDatabaseTitle, "KillRight - Database" },
        { UiText.MessageSchemaNewer, "This database's schema version ({0}) is newer than this build supports ({1}). Install a newer version of KillRight to continue." },
        { UiText.MessageSchemaNoMigrationPath, "This database's schema version ({0}) has no migration path to the version this build requires ({1})." },
        { UiText.MessageSchemaTitle, "KillRight - Schema Version" },
        { UiText.MessageUnexpectedErrorTitle, "KillRight - Unexpected Error" },
        { UiText.MenuTabDeveloper, "Developer" },
        { UiText.MenuColumnsDragGlyph, "⠿" },
        { UiText.MenuAppearancePercent, "{0} %" },
        { UiText.MenuIgnoreListTypeCorporation, "Corporation" },
        { UiText.HighlightColourBlue, "Blue" },
        { UiText.HighlightColourGreen, "Green" },
        { UiText.HighlightColourPurple, "Purple" },
        { UiText.HighlightColourOrange, "Orange" },
        { UiText.HighlightColourPink, "Pink" },
        { UiText.HighlightColourYellow, "Yellow" },
        { UiText.HighlightColourTeal, "Teal" },
        { UiText.HighlightColourGray, "Gray" },
        { UiText.HighlightDefaultGlyph, "/" },
        { UiText.PlaceholderEmDash, "—" },
        { UiText.LastActivityKill, "Kill" },
        { UiText.LastActivityLoss, "Loss" },
        { UiText.GridSlashPair, "{0}/{1}" },
        { UiText.GridSpacedSlashPair, "{0} / {1}" },
        { UiText.GridNameWithGroupCount, "{0} [{1}]" },
        { UiText.GridCodeWithCount, "{0} ({1})" },
        { UiText.InfoSheetSourceSeparator, ", " },
        { UiText.DeveloperQueryPilotRefreshStatus, "Pilot Refresh Status" },
        { UiText.DeveloperQueryLatestKillmailPerPilot, "Latest Killmail Per Pilot" },
        { UiText.DeveloperQueryKillmailCountPerPilot, "Killmail Count Per Pilot" },
        { UiText.DeveloperQueryDuplicateKillmailCheck, "Duplicate Killmail Check" },
        { UiText.DeveloperQueryExpiredKillmailCheck, "Expired Killmail Check" },
        { UiText.DeveloperQueryRecentKillmailRows, "Recent Killmail Rows" },
        { UiText.DeveloperQueryShipUsageCheck, "Ship Usage Check" },
        { UiText.DeveloperQueryAttackerWeaponTypeCheck, "Attacker Weapon Type Check" },
        { UiText.DeveloperQueryZKillStatisticsCacheRows, "zKill Statistics Cache Rows" },
        { UiText.DeveloperQueryZKillStatisticsCacheCount, "zKill Statistics Cache Count" },
        { UiText.DeveloperQueryExpiredZKillStatisticsCacheRows, "Expired zKill Statistics Cache Rows" },
        { UiText.DeveloperQueryActivityCacheRows, "Activity Cache Rows" },
        { UiText.DeveloperQueryIdentityCacheRows, "Identity Cache Rows" },
        { UiText.DeveloperQueryGroupDetectionPairsBySharedKillCount, "Group Detection: Pairs By Shared Kill Count" },
        { UiText.DeveloperQueryGroupDetectionAfterSplitCandidatePairs, "Group Detection: After-Split Candidate Pairs" },
        { UiText.DeveloperQueryGroupDetectionGatedOutPairsCurrentSameCorpAlliance, "Group Detection: Gated-Out Pairs (Current Same Corp/Alliance)" },
        { UiText.DeveloperQueryGroupDetectionUnscannedHubCandidates, "Group Detection: Unscanned Hub Candidates" },
        { UiText.DeveloperQueryGroupDetectionPairsWithMultipleIntermediaryCandidates, "Group Detection: Pairs With Multiple Intermediary Candidates" },
        { UiText.DeveloperQueryGroupDetectionTopHubCandidates, "Group Detection: Top Hub Candidates" },
        { UiText.DeveloperValueNone, "(none)" },
        { UiText.DeveloperClockFormat, "Current UTC:   {0:yyyy-MM-dd HH:mm:ss} UTC\nEffective UTC: {1:yyyy-MM-dd HH:mm:ss} UTC\nOffset Days:   {2:+#;-#;0}" },
        { UiText.DeveloperSummaryFormat, "Identity Cache Rows:      {0}\nActivity Cache Rows:      {1}\nRecent Killmail Rows:     {2}\nDuplicate Killmail Rows:  {3}\nExpired Killmail Rows:    {4}\nSchema Version:           {5}\nAlpha Release Locked:     {6}\nQualification Threshold (Configured): {7}\nQualification Threshold (Stored):     {8}\nSDE Build Number:         {9}\nSDE Last Checked UTC:     {10:yyyy-MM-dd HH:mm:ss} UTC\nSDE Last Updated UTC:     {11:yyyy-MM-dd HH:mm:ss} UTC\nSDE Last Check Result:    {12}" },
        { UiText.DeveloperDiagnosticSummaryFormat, "Diagnostic Summary\n------------------\nCurrent UTC:              {0:yyyy-MM-dd HH:mm:ss} UTC\nEffective UTC:            {1:yyyy-MM-dd HH:mm:ss} UTC\nOffset Days:              {2:+#;-#;0}\n\nIdentity Cache Rows:      {3}\nActivity Cache Rows:      {4}\nRecent Killmail Rows:     {5}\nDuplicate Killmail Rows:  {6}\nExpired Killmail Rows:    {7}\nSchema Version:           {8}\nAlpha Release Locked:     {9}\nQualification Threshold (Configured): {10}\nQualification Threshold (Stored):     {11}\n\nSDE Build Number:         {12}\nSDE Last Checked UTC:     {13:yyyy-MM-dd HH:mm:ss} UTC\nSDE Last Updated UTC:     {14:yyyy-MM-dd HH:mm:ss} UTC\nSDE Last Check Result:    {15}" },
        { UiText.DeveloperQueryResultTitle, "Diagnostics Query" },
        { UiText.DeveloperQueryResultNoRows, "0 rows" },
        { UiText.DeveloperGroupTimingFormat, "Direct Analysis:  {0} ms\nChain Analysis:   {1} ms" },
        { UiText.DeveloperDiagnosticComponent, "Component" },
        { UiText.DeveloperDiagnosticValue, "Value" },
        { UiText.DeveloperDiagnosticFailure, "Failure" },
        { UiText.DeveloperDiagnosticHistoricalCapability, "Historical Capability" },
        { UiText.DeveloperDiagnosticSurvivability, "Survivability" },
        { UiText.DeveloperDiagnosticLossQuality, "Loss Quality" },
        { UiText.DeveloperDiagnosticRecentActivityModifier, "Recent Activity Modifier" },
        { UiText.DeveloperDiagnosticSecurityModifier, "Security Modifier" },
        { UiText.DeveloperDiagnosticScore, "Score" },
        { UiText.DeveloperDiagnosticCoverageStartPresent, "Coverage Start Present" },
        { UiText.DeveloperDiagnosticObservedDays, "Observed Days" },
        { UiText.DeveloperDiagnosticCountedKills, "Counted Kills" },
        { UiText.DeveloperDiagnosticDailyRate, "Daily Rate" },
        { UiText.DeveloperDiagnosticGateRule, "Gate Rule" },
        { UiText.DeveloperDiagnosticGateCap, "Gate Cap" },
        { UiText.DeveloperDiagnosticFloorApplied, "Floor Applied" },
        { UiText.DeveloperDiagnosticPilotA, "PilotA" },
        { UiText.DeveloperDiagnosticPilotB, "PilotB" },
        { UiText.DeveloperDiagnosticQualifies, "Qualifies" },
        { UiText.DeveloperDiagnosticGatedByCurrentMembership, "GatedByCurrentMembership" },
        { UiText.DeveloperDiagnosticAfterSplitBranch, "AfterSplitBranch" },
        { UiText.DeveloperDiagnosticCountedSharedKills, "CountedSharedKills" },
        { UiText.DeveloperDiagnosticSplitBonusApplied, "SplitBonusApplied" },
        { UiText.DeveloperDiagnosticGangQuality, "GangQuality" },
        { UiText.DeveloperDiagnosticSampleFactor, "SampleFactor" },
        { UiText.DeveloperDiagnosticStrength, "Strength" },
        { UiText.DeveloperDiagnosticConfidence, "Confidence" },
        { UiText.DeveloperDiagnosticLastCountedKillTimeUtc, "LastCountedKillTimeUtc" },
        { UiText.DeveloperDiagnosticContributingKillmails, "ContributingKillmails" },
        { UiText.DeveloperDiagnosticPilotC, "PilotC" },
        { UiText.DeveloperDiagnosticIntermediaryPilot, "IntermediaryPilot" },
        { UiText.DeveloperDiagnosticIntermediaryInScan, "IntermediaryInScan" },
        { UiText.DeveloperDiagnosticLinkAbCountedSharedKills, "LinkAbCountedSharedKills" },
        { UiText.DeveloperDiagnosticLinkAbStrength, "LinkAbStrength" },
        { UiText.DeveloperDiagnosticLinkAbConfidence, "LinkAbConfidence" },
        { UiText.DeveloperDiagnosticLinkCbCountedSharedKills, "LinkCbCountedSharedKills" },
        { UiText.DeveloperDiagnosticLinkCbStrength, "LinkCbStrength" },
        { UiText.DeveloperDiagnosticLinkCbConfidence, "LinkCbConfidence" },
        { UiText.DeveloperDiagnosticChainAgeDays, "ChainAgeDays" },
        { UiText.DeveloperDiagnosticChainStrengthForThisIntermediary, "ChainStrengthForThisIntermediary" },
        { UiText.DeveloperDiagnosticIsStrongestIntermediaryForPair, "IsStrongestIntermediaryForPair" },
        { UiText.DeveloperDiagnosticPairDistinctIntermediaryCount, "PairDistinctIntermediaryCount" },
        { UiText.DeveloperDiagnosticPairIntermediaryBonus, "PairIntermediaryBonus" },
        { UiText.DeveloperDiagnosticPairChainConfidence, "PairChainConfidence" },
        { UiText.DeveloperDiagnosticScannedPilotsLinkedCount, "ScannedPilotsLinkedCount" },
        { UiText.DeveloperDiagnosticNoResponse, "no_response" },
        { UiText.DeveloperDiagnosticSame, "same" },
        { UiText.DeveloperDiagnosticNotSame, "not-same" },
        { UiText.DeveloperDiagnosticKillmailFormat, "{0}@{1}({2}, gang {3})" },
        { UiText.DeveloperDiagnosticKillmailSeparator, "; " },
    };

    [Theory]
    [MemberData(nameof(MovedStrings))]
    public void MovedString_IsReadFromTheResourceSetWithItsFormerWording(string actual, string expected)
    {
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(IgnoreEntryType.Pilot, "Pilot")]
    [InlineData(IgnoreEntryType.Corporation, "Corporation")]
    [InlineData(IgnoreEntryType.Alliance, "Alliance")]
    public void EntityTypeName_EveryType_ReadsItsFormerWording(IgnoreEntryType type, string expected)
    {
        Assert.Equal(expected, UiText.EntityTypeName(type));
    }

    [Fact]
    public void HighlightSwatches_Names_ComeFromTheResourceSet()
    {
        Assert.Equal(
            new[] { "Blue", "Green", "Purple", "Orange", "Pink", "Yellow", "Teal", "Gray" },
            HighlightSwatchPalette.Swatches.Select(swatch => swatch.Name));
    }

    [Fact]
    public void GroupCountAnnotator_NoRelationships_ShowsTheResourceSetPlaceholder()
    {
        var rows = new[] { new PilotReportRow() };

        PilotGroupCountAnnotator.Annotate(rows, [new(0, 0, 0)]);

        Assert.Equal($"{UiText.PlaceholderDash}/{UiText.PlaceholderDash}", rows[0].Group);
        Assert.Equal(UiText.PlaceholderDash, rows[0].FactionWarfare);
    }

    [Fact]
    public void LastActivitySummaryBuilder_Loss_ShowsTheResourceSetPlaceholder()
    {
        var lastActivity = new PilotRecentKillmail(
            DateTimeOffset.UnixEpoch, zKillActivityType.Loss, 30000142, 587, null, null, null);

        var summary = PilotLastActivitySummaryBuilder.Build(lastActivity, null);

        Assert.NotNull(summary);
        Assert.Equal(UiText.LastActivityLoss, summary.KillLoss);
        Assert.Equal(
            Enumerable.Repeat(UiText.PlaceholderEmDash, 5),
            new[] { summary.System, summary.Ship, summary.Weapon, summary.Victim, summary.Attackers });
    }

    [Theory]
    [InlineData(1, 2, "This database's schema version (1) is newer than this build supports (2). Install a newer version of KillRight to continue.")]
    public void FormatSchemaNewer_Versions_KeepsTheFormerWording(int stored, int current, string expected)
    {
        Assert.Equal(expected, UiText.FormatSchemaNewer(stored, current));
    }

    [Fact]
    public void FormatDiagnosticKillmail_BothOutcomes_KeepTheFormerWording()
    {
        Assert.Equal("7@t(same, gang 3)", UiText.FormatDiagnosticKillmail(7, "t", true, 3));
        Assert.Equal("7@t(not-same, gang 3)", UiText.FormatDiagnosticKillmail(7, "t", false, 3));
    }
}
