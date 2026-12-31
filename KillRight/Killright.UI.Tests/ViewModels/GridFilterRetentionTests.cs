using Killright.Core.Engine;
using Killright.UI.ViewModels;
using Xunit;

namespace Killright.UI.Tests.ViewModels;

public sealed class GridFilterRetentionTests
{
    private static PilotReportRow Row(long id, long? corp = null, long? alliance = null, PilotRelationship[]? relationships = null) =>
        new()
        {
            CharacterId = id,
            Pilot = $"Pilot {id}",
            CorporationId = corp,
            AllianceId = alliance,
            GroupRelationships = relationships ?? Array.Empty<PilotRelationship>()
        };

    private static List<long> Visible(GridFilterState state, IEnumerable<PilotReportRow> rows) =>
        rows.Where(state.IsVisible).Select(row => row.CharacterId!.Value).ToList();

    [Fact]
    public void IgnoreFilter_SurvivesANewScan()
    {
        var state = new GridFilterState();
        state.Add(Row(1, corp: 10), GridFilterField.Corporation, GridFilterMode.Ignore);
        var scan = new[] { Row(2, corp: 10), Row(3, corp: 20) };

        Assert.True(state.RetainForNewScan(scan, _ => false));

        Assert.Equal(new long[] { 3 }, Visible(state, scan));
        Assert.Equal("(I) ", state.HeaderPrefix(Killright.UI.UiState.ColumnIds.Corporation));
    }

    [Fact]
    public void FilterToFilter_SurvivesANewScan()
    {
        var state = new GridFilterState();
        state.Add(Row(1, alliance: 5), GridFilterField.Alliance, GridFilterMode.FilterTo);
        var scan = new[] { Row(2, alliance: 5), Row(3, alliance: 6) };

        Assert.True(state.RetainForNewScan(scan, _ => false));

        Assert.Equal(new long[] { 2 }, Visible(state, scan));
        Assert.Equal("(F) ", state.HeaderPrefix(Killright.UI.UiState.ColumnIds.Alliance));
    }

    [Fact]
    public void PilotFilter_SurvivesANewScanAndIsRetargetedToTheNewRows()
    {
        var oldPilot = Row(1, corp: 10);
        var state = new GridFilterState();
        state.ApplyPilotFilter(oldPilot, new[] { oldPilot, Row(2, corp: 20) }, _ => false);
        var newPilot = Row(1, corp: 10);
        var scan = new[] { newPilot, Row(2, corp: 20), Row(3, corp: 30) };

        Assert.True(state.RetainForNewScan(scan, _ => false));

        Assert.True(state.IsPilotFilterActive);
        Assert.Same(newPilot, state.PilotFilterPilot);
        Assert.Equal(new long[] { 1 }, Visible(state, scan));
        Assert.Equal("(F) ", state.HeaderPrefix(Killright.UI.UiState.ColumnIds.Pilot));
    }

    [Fact]
    public void PilotFilter_KeepsRelatedRowsInTheNewScan()
    {
        var oldPilot = Row(1, corp: 10);
        var state = new GridFilterState();
        state.ApplyPilotFilter(oldPilot, new[] { oldPilot }, _ => false);
        var link = new PilotRelationship(1, 2, RelationshipLinkType.Direct, 50, 80, null, null, null);
        var scan = new[] { Row(1, corp: 10, relationships: new[] { link }), Row(2, corp: 20, relationships: new[] { link }), Row(3, corp: 30) };

        Assert.True(state.RetainForNewScan(scan, _ => false));

        Assert.Equal(new long[] { 1, 2 }, Visible(state, scan));
    }

    [Fact]
    public void PilotFilter_WhosePilotIsAbsentClearsOnlyThePilotFilter()
    {
        var oldPilot = Row(1, corp: 10);
        var state = new GridFilterState();
        state.Add(oldPilot, GridFilterField.Corporation, GridFilterMode.Ignore);
        state.ApplyPilotFilter(oldPilot, new[] { oldPilot }, _ => false);
        var scan = new[] { Row(2, corp: 10), Row(3, corp: 30) };

        Assert.False(state.RetainForNewScan(scan, _ => false));

        Assert.False(state.IsPilotFilterActive);
        Assert.Null(state.PilotFilterPilot);
        Assert.Equal(new long[] { 3 }, Visible(state, scan));
        Assert.Equal(string.Empty, state.HeaderPrefix(Killright.UI.UiState.ColumnIds.Pilot));
        Assert.Equal("(I) ", state.HeaderPrefix(Killright.UI.UiState.ColumnIds.Corporation));
    }

    [Fact]
    public void PilotFilter_WhosePilotIsAbsentClearsEveryFilterWhenTheKeptOnesLeaveNoRow()
    {
        var oldPilot = Row(1, corp: 10);
        var state = new GridFilterState();
        state.Add(oldPilot, GridFilterField.Corporation, GridFilterMode.FilterTo);
        state.ApplyPilotFilter(oldPilot, new[] { oldPilot }, _ => false);
        var scan = new[] { Row(2, corp: 20), Row(3, corp: 30) };

        Assert.False(state.RetainForNewScan(scan, _ => false));

        Assert.False(state.IsActive);
        Assert.Equal(new long[] { 2, 3 }, Visible(state, scan));
        Assert.Equal(string.Empty, state.HeaderPrefix(Killright.UI.UiState.ColumnIds.Corporation));
    }

    [Fact]
    public void KeptFiltersWithNoVisibleRow_ClearEveryFilter()
    {
        var state = new GridFilterState();
        state.Add(Row(1, corp: 10), GridFilterField.Corporation, GridFilterMode.FilterTo);
        state.Add(Row(1, alliance: 5), GridFilterField.Alliance, GridFilterMode.Ignore);
        var scan = new[] { Row(2, corp: 20), Row(3, corp: 30) };

        Assert.False(state.RetainForNewScan(scan, _ => false));

        Assert.False(state.IsActive);
        Assert.Equal(new long[] { 2, 3 }, Visible(state, scan));
        Assert.Equal(string.Empty, state.HeaderPrefix(Killright.UI.UiState.ColumnIds.Corporation));
    }

    [Fact]
    public void NoFilters_ReportsKeptAndStaysInactive()
    {
        var state = new GridFilterState();

        Assert.True(state.RetainForNewScan(new[] { Row(1) }, _ => false));
        Assert.False(state.IsActive);
    }

    [Fact]
    public void CtrlRClear_StillClearsEveryFilter()
    {
        var pilot = Row(1, corp: 10);
        var state = new GridFilterState();
        state.Add(pilot, GridFilterField.Corporation, GridFilterMode.FilterTo);
        state.ApplyPilotFilter(pilot, new[] { pilot }, _ => false);

        state.Clear();

        Assert.False(state.IsActive);
        Assert.Null(state.PilotFilterPilot);
    }

    [Fact]
    public void NewScan_ReleasesAHeldPilot()
    {
        var hold = new PilotHoldState();
        hold.ToggleHold(Row(1));

        hold.Reset();

        Assert.Null(hold.Held);
    }
}
