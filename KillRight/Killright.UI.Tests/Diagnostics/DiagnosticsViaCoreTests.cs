using System.Data;
using Killright.Core.Engine;
using Killright.Core.Tests.Engine;
using Killright.Shared.Diagnostics;
using Killright.UI.Diagnostics;
using Xunit;

namespace Killright.UI.Tests.Diagnostics;

public sealed class DiagnosticsViaCoreTests
{
    private const long Lukas = 95465499;
    private const long Tral = 91321792;

    private const string Threat =
        "{\"character_id\":95465499,\"diagnostics\":{\"historical_capability\":10,\"survivability\":5,\"loss_quality\":4,"
        + "\"recent_activity_modifier\":2.125,\"security_modifier\":-1,\"score\":21,\"coverage_start_present\":true,"
        + "\"observed_days\":14.5,\"counted_kills\":3,\"daily_rate\":0.2145,\"gate_rule\":\"few_kills\",\"gate_cap\":40,\"floor_applied\":false}}";

    private const string Group =
        "{\"character_id\":95465499,\"diagnostics\":{"
        + "\"direct_relationships\":[{\"pilot_a_character_id\":95465499,\"pilot_b_character_id\":91321792,\"gated_by_current_membership\":false,"
        + "\"after_split_branch\":\"same\",\"contributing_killmails\":["
        + "{\"killmail_id\":7,\"kill_time_utc\":\"2026-09-01T00:00:00Z\",\"is_same_corporation_or_alliance\":true,\"unique_attacker_count\":2},"
        + "{\"killmail_id\":8,\"kill_time_utc\":\"2026-09-02T00:00:00Z\",\"is_same_corporation_or_alliance\":false,\"unique_attacker_count\":3}],"
        + "\"counted_shared_kills\":2,\"split_bonus_applied\":true,\"qualifies\":true,\"last_counted_kill_time_utc\":\"2026-09-02T00:00:00Z\","
        + "\"gang_quality\":0.456,\"sample_factor\":1.0,\"strength\":55,\"confidence\":66},"
        + "{\"pilot_a_character_id\":1,\"pilot_b_character_id\":2,\"contributing_killmails\":[]}],"
        + "\"chains\":[{\"pilot_a_character_id\":1,\"pilot_c_character_id\":3,\"intermediary_pilot_character_id\":2,\"intermediary_in_scan\":true,"
        + "\"link_ab_counted_shared_kills\":4,\"link_ab_strength\":5,\"link_ab_confidence\":6,\"link_cb_counted_shared_kills\":7,"
        + "\"link_cb_strength\":8,\"link_cb_confidence\":9,\"chain_age_days\":3.456,\"chain_strength_for_this_intermediary\":10,"
        + "\"is_strongest_intermediary_for_pair\":true,\"pair_distinct_intermediary_count\":11,\"pair_intermediary_bonus\":12,\"pair_chain_confidence\":13}],"
        + "\"hubs\":[{\"intermediary_pilot_character_id\":2,\"intermediary_in_scan\":false,\"scanned_pilots_linked_count\":5}],"
        + "\"direct_analysis_duration_ms\":1,\"chain_analysis_duration_ms\":2}}";

    [Fact]
    public async Task Threat_Result_FillsTheComponentTable()
    {
        var table = await ThreatTableAsync(new StubRuntime(Threat), new FakeEngineInputReader());

        Assert.Equal(["Component", "Value"], ColumnNames(table));
        Assert.Equal(
            [
                "Historical Capability|10", "Survivability|5", "Loss Quality|4",
                $"Recent Activity Modifier|{2.125.ToString("0.###")}", "Security Modifier|-1", "Score|21",
                "Coverage Start Present|True", $"Observed Days|{14.5.ToString("0.###")}", "Counted Kills|3",
                $"Daily Rate|{0.2145.ToString("0.###")}", "Gate Rule|few_kills", "Gate Cap|40", "Floor Applied|False"
            ],
            Rows(table));
    }

    [Theory]
    [InlineData("{\"failure\":\"engine_broke\"}", "engine_broke")]
    [InlineData("{}", "no_response")]
    [InlineData("null", "no_response")]
    public async Task Threat_NoDiagnostics_ShowsTheFailure(string response, string expected)
    {
        var table = await ThreatTableAsync(new StubRuntime(response), new FakeEngineInputReader());

        Assert.Equal([$"Failure|{expected}"], Rows(table));
    }

    [Fact]
    public async Task Group_Result_FillsTheThreeTables()
    {
        var (direct, chains, hubs, directMs, chainMs) = await GroupTablesAsync(new StubRuntime(Group), new FakeEngineInputReader(), [Lukas, Tral]);

        Assert.Equal((1L, 2L), (directMs, chainMs));
        Assert.Equal(13, direct.Columns.Count);
        Assert.Equal(16, chains.Columns.Count);
        Assert.Equal(3, hubs.Columns.Count);
        Assert.Equal(
            [
                "95465499|91321792|True|False|same|2|True|"
                    + $"{0.456.ToString("0.##")}|1|55|66|2026-09-02T00:00:00Z|"
                    + "7@2026-09-01T00:00:00Z(same, gang 2); 8@2026-09-02T00:00:00Z(not-same, gang 3)",
                "1|2|False|False||0|False||||||"
            ],
            Rows(direct));
        Assert.Equal([$"1|3|2|True|4|5|6|7|8|9|{3.456.ToString("0.##")}|10|True|11|12|13"], Rows(chains));
        Assert.Equal(["2|False|5"], Rows(hubs));
    }

    [Theory]
    [InlineData("{\"failure\":\"engine_broke\"}")]
    [InlineData("{}")]
    public async Task Group_NoDiagnostics_GivesEmptyTables(string response)
    {
        var (direct, chains, hubs, directMs, chainMs) = await GroupTablesAsync(new StubRuntime(response), new FakeEngineInputReader(), [Lukas, Tral]);

        Assert.Empty(direct.Columns);
        Assert.Empty(chains.Columns);
        Assert.Empty(hubs.Columns);
        Assert.Equal((0L, 0L), (directMs, chainMs));
    }

    [Fact]
    public async Task Group_NoScannedIds_GivesEmptyTablesWithoutCallingTheEngine()
    {
        var runtime = new StubRuntime(Group);

        var (direct, _, _, _, _) = await GroupTablesAsync(runtime, new FakeEngineInputReader(), []);

        Assert.Empty(direct.Columns);
        Assert.Equal(0, runtime.Calls);
    }

    [Fact]
    public async Task Client_NullArguments_Throw()
    {
        var runtime = new StubRuntime(Group);
        var client = new EngineDiagnosticsClient(runtime, new FakeEngineInputReader());

        Assert.Throws<ArgumentNullException>("runtime", () => new EngineDiagnosticsClient(null!, new FakeEngineInputReader()));
        Assert.Throws<ArgumentNullException>("inputReader", () => new EngineDiagnosticsClient(runtime, null!));
        await Assert.ThrowsAsync<ArgumentNullException>("scannedCharacterIds", () => client.DiagnoseGroupDetectionAsync(null!));
    }

    private static async Task<DataTable> ThreatTableAsync(IKillrightEngineRuntime runtime, IEngineInputReader reader) =>
        EngineDiagnosticsTables.Threat(await new EngineDiagnosticsClient(runtime, reader).DiagnoseThreatAsync(Lukas));

    private static async Task<(DataTable Direct, DataTable Chains, DataTable Hubs, long DirectMs, long ChainMs)> GroupTablesAsync(
        IKillrightEngineRuntime runtime,
        IEngineInputReader reader,
        long[] scannedCharacterIds)
    {
        var result = EngineDiagnosticsTables.Group(
            await new EngineDiagnosticsClient(runtime, reader).DiagnoseGroupDetectionAsync(scannedCharacterIds));

        return (result.DirectRelationships, result.Chains, result.Hubs, result.DirectAnalysisDurationMs, result.ChainAnalysisDurationMs);
    }

    private static string[] ColumnNames(DataTable table) =>
        table.Columns.Cast<DataColumn>().Select(column => column.ColumnName).ToArray();

    private static string[] Rows(DataTable table) =>
        table.Rows.Cast<DataRow>().Select(row => string.Join('|', row.ItemArray)).ToArray();

    private sealed class StubRuntime(string response) : IKillrightEngineRuntime
    {
        public int Calls { get; private set; }

        public bool IsAvailable => true;

        public Task<string> AnalyzePilotAsync(
            string requestJson,
            CancellationToken cancellationToken = default,
            ScanTimings? timings = null,
            long? timingCharacterId = null) => throw new NotSupportedException();

        public Task<string> DiagnoseGroupDetectionAsync(string requestJson, CancellationToken cancellationToken = default) => Respond();

        public Task<string> DiagnoseThreatAsync(string requestJson, CancellationToken cancellationToken = default) => Respond();

        public void Dispose()
        {
        }

        private Task<string> Respond()
        {
            Calls++;

            return Task.FromResult(response);
        }
    }
}
