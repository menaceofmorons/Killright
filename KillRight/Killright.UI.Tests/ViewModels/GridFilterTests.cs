using System.Windows.Input;
using Killright.Core.Engine;
using Killright.Core.Style;
using Killright.UI.UiState;
using Killright.UI.ViewModels;
using Xunit;

namespace Killright.UI.Tests.ViewModels;

public sealed class GridFilterTests
{
    private const long NpcCorporationId = 1000001;

    private readonly PilotHoldState _hold = new();
    private readonly GridFilter _filter;

    public GridFilterTests()
    {
        _filter = new GridFilter(_hold, corporationId => corporationId == NpcCorporationId);
    }

    private static PilotReportRow Row(
        long id,
        long? corp = null,
        long? alliance = null,
        long? faction = null,
        StyleClassification general = StyleClassification.Unknown,
        StyleClassification recent = StyleClassification.Unknown,
        string style = "",
        PilotRelationship[]? relationships = null) =>
        new()
        {
            CharacterId = id,
            Pilot = $"Pilot {id}",
            CorporationId = corp,
            Corporation = corp is null ? "unk" : $"Corp {corp}",
            AllianceId = alliance,
            Alliance = alliance is null ? string.Empty : $"Alliance {alliance}",
            FactionId = faction,
            FactionWarfare = faction is null ? "-" : "Ca",
            Style = style,
            GeneralStyleClassification = general,
            RecentStyleClassification = recent,
            GroupRelationships = relationships ?? Array.Empty<PilotRelationship>()
        };

    private static PilotRelationship Link(long a, long b, RelationshipLinkType type) =>
        new(a, b, type, 50, 80, null, null, null);

    private List<long> Visible(params PilotReportRow[] rows) =>
        rows.Where(_filter.IsVisible).Select(row => row.CharacterId!.Value).ToList();

    [Theory]
    [InlineData(GridFilterField.Corporation, ColumnIds.Corporation)]
    [InlineData(GridFilterField.Alliance, ColumnIds.Alliance)]
    [InlineData(GridFilterField.FactionWarfare, ColumnIds.FactionWarfare)]
    public void Ignore_HidesRowsWithTheSameId(GridFilterField field, string columnId)
    {
        var target = Row(1, corp: 10, alliance: 5, faction: 500001);
        var sameIdOtherText = Row(2, corp: 10, alliance: 5, faction: 500001);
        sameIdOtherText.Corporation = "Corp 10 [9]";
        sameIdOtherText.Alliance = "Alliance 5 [9]";
        sameIdOtherText.FactionWarfare = "Ca (9)";
        var other = Row(3, corp: 20, alliance: 6, faction: 500002);

        Assert.True(_filter.Add(target, field, GridFilterMode.Ignore));

        Assert.Equal(new long[] { 3 }, Visible(target, sameIdOtherText, other));
        Assert.Equal("(I) ", _filter.HeaderPrefix(columnId));
    }

    [Theory]
    [InlineData(GridFilterField.Corporation, ColumnIds.Corporation)]
    [InlineData(GridFilterField.Alliance, ColumnIds.Alliance)]
    [InlineData(GridFilterField.FactionWarfare, ColumnIds.FactionWarfare)]
    public void FilterTo_ShowsOnlyRowsWithTheSameId(GridFilterField field, string columnId)
    {
        var target = Row(1, corp: 10, alliance: 5, faction: 500001);
        var sameId = Row(2, corp: 10, alliance: 5, faction: 500001);
        var other = Row(3, corp: 20, alliance: 6, faction: 500002);
        var blank = Row(4);

        Assert.True(_filter.Add(target, field, GridFilterMode.FilterTo));

        Assert.Equal(new long[] { 1, 2 }, Visible(target, sameId, other, blank));
        Assert.Equal("(F) ", _filter.HeaderPrefix(columnId));
    }

    [Theory]
    [InlineData(GridFilterField.GeneralStyle, GridFilterMode.Ignore, new long[] { 4 })]
    [InlineData(GridFilterField.GeneralStyle, GridFilterMode.FilterTo, new long[] { 1, 2, 3 })]
    [InlineData(GridFilterField.RecentStyle, GridFilterMode.Ignore, new long[] { 4 })]
    [InlineData(GridFilterField.RecentStyle, GridFilterMode.FilterTo, new long[] { 1, 2, 3 })]
    public void Style_MatchesTheBaseCodeIgnoringSuffixes(GridFilterField field, GridFilterMode mode, long[] expected)
    {
        var solo = Row(1, general: StyleClassification.Solo, recent: StyleClassification.Solo, style: "S/S");
        var beginner = Row(2, general: StyleClassification.SoloBeginner, recent: StyleClassification.SoloBeginner, style: "Sb/Sb");
        var podder = Row(3, general: StyleClassification.SoloBeginner, recent: StyleClassification.Solo, style: "Sbx/Sx");
        var gang = Row(4, general: StyleClassification.Gang, recent: StyleClassification.Gang, style: "G/G");

        Assert.True(_filter.Add(solo, field, mode));

        Assert.Equal(expected, Visible(solo, beginner, podder, gang));
    }

    [Fact]
    public void Style_SlotsAreMatchedIndependently()
    {
        var a = Row(1, general: StyleClassification.Solo, recent: StyleClassification.Gang);
        var b = Row(2, general: StyleClassification.Gang, recent: StyleClassification.Solo);

        _filter.Add(a, GridFilterField.RecentStyle, GridFilterMode.FilterTo);

        Assert.Equal(new long[] { 1 }, Visible(a, b));
        Assert.Equal("(F) ", _filter.HeaderPrefix(ColumnIds.Style));
    }

    [Fact]
    public void FieldsFor_OffersTheFieldsOfTheClickedColumn()
    {
        var row = Row(1, corp: 10, alliance: 5, faction: 500001, general: StyleClassification.Solo, recent: StyleClassification.Gang);

        Assert.Equal(new[] { GridFilterField.Corporation }, GridFilter.FieldsFor(ColumnIds.Corporation, row));
        Assert.Equal(new[] { GridFilterField.Alliance }, GridFilter.FieldsFor(ColumnIds.Alliance, row));
        Assert.Equal(new[] { GridFilterField.FactionWarfare }, GridFilter.FieldsFor(ColumnIds.FactionWarfare, row));
        Assert.Equal(new[] { GridFilterField.GeneralStyle, GridFilterField.RecentStyle }, GridFilter.FieldsFor(ColumnIds.Style, row));
        Assert.Empty(GridFilter.FieldsFor(ColumnIds.Threat, row));
        Assert.Empty(GridFilter.FieldsFor(null, row));
    }

    [Theory]
    [InlineData(ColumnIds.Corporation)]
    [InlineData(ColumnIds.Alliance)]
    [InlineData(ColumnIds.FactionWarfare)]
    [InlineData(ColumnIds.Style)]
    public void UnkCorporationBlankAllianceAndBlankFactionWarfare_CannotBeFiltered(string columnId)
    {
        var blank = Row(1);

        Assert.Empty(GridFilter.FieldsFor(columnId, blank));

        foreach (var field in Enum.GetValues<GridFilterField>())
            Assert.False(_filter.Add(blank, field, GridFilterMode.Ignore));

        Assert.Equal(new long[] { 1 }, Visible(blank));
    }

    [Fact]
    public void FieldsFor_OffersOnlyTheStyleSlotThatHasACode()
    {
        var row = Row(1, recent: StyleClassification.Gang);

        Assert.Equal(new[] { GridFilterField.RecentStyle }, GridFilter.FieldsFor(ColumnIds.Style, row));
    }

    [Fact]
    public void PilotFilter_ShowsThePilotSameCorporationSameAllianceDirectAndChain()
    {
        var pilot = Row(1, corp: 10, alliance: 5);
        var sameCorp = Row(2, corp: 10);
        var sameAlliance = Row(3, corp: 30, alliance: 5);
        var direct = Row(4, corp: 40, relationships: new[] { Link(4, 1, RelationshipLinkType.Direct) });
        var chain = Row(5, corp: 50, relationships: new[] { Link(1, 5, RelationshipLinkType.Chain) });
        var unrelated = Row(6, corp: 60);
        var rows = new[] { pilot, sameCorp, sameAlliance, direct, chain, unrelated };

        Assert.True(_filter.ApplyPilotFilter(pilot, rows));

        Assert.Equal(new long[] { 1, 2, 3, 4, 5 }, Visible(rows));
        Assert.True(_filter.IsPilotFilterActive);
        Assert.Equal("(F) ", _filter.HeaderPrefix(ColumnIds.Pilot));
    }

    [Fact]
    public void PilotFilter_NeverCountsAnNpcCorporationAsShared()
    {
        var pilot = Row(1, corp: NpcCorporationId);
        var npcMate = Row(2, corp: NpcCorporationId);

        _filter.ApplyPilotFilter(pilot, new[] { pilot, npcMate });

        Assert.Equal(new long[] { 1 }, Visible(pilot, npcMate));
    }

    [Fact]
    public void PilotFilter_GovernsTheRelationshipPilotAndTurnsHighlightOff()
    {
        var pilot = Row(1, corp: 10);
        var held = Row(2, corp: 20);
        var hovered = Row(3, corp: 30);
        _hold.ToggleHold(held);
        _hold.Hover(hovered);

        _filter.ApplyPilotFilter(pilot, new[] { pilot, held, hovered });

        Assert.Same(pilot, _hold.RelationshipPilot);
        Assert.Null(_hold.HighlightPilot);
        Assert.Null(_hold.Hovered);
        Assert.Same(held, _hold.Held);
    }

    [Fact]
    public void PilotFilter_CannotBeAppliedAgainWhileOn()
    {
        var first = Row(1, corp: 10);
        var second = Row(2, corp: 20);
        _filter.ApplyPilotFilter(first, new[] { first, second });

        Assert.False(_filter.ApplyPilotFilter(second, new[] { first, second }));

        Assert.Same(first, _hold.Filtered);
        Assert.Equal(new long[] { 1 }, Visible(first, second));
    }

    [Fact]
    public void PilotFilter_UnresolvedPilotChangesNothing()
    {
        var unresolved = new PilotReportRow { CharacterId = null };
        var hovered = Row(2);
        _hold.Hover(hovered);

        Assert.False(_filter.ApplyPilotFilter(unresolved, new[] { unresolved, hovered }));

        Assert.False(_filter.IsPilotFilterActive);
        Assert.Same(hovered, _hold.Hovered);
        Assert.Null(_hold.Filtered);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Filters_StackInAnyOrder(bool pilotFilterFirst)
    {
        var pilot = Row(1, corp: 10, alliance: 5);
        var mate = Row(2, corp: 10, alliance: 5, faction: 500001);
        var ignored = Row(3, corp: 30, alliance: 5);
        var outsider = Row(4, corp: 10, alliance: 9);
        var rows = new[] { pilot, mate, ignored, outsider };

        if (pilotFilterFirst)
            _filter.ApplyPilotFilter(pilot, rows);

        _filter.Add(ignored, GridFilterField.Corporation, GridFilterMode.Ignore);
        _filter.Add(pilot, GridFilterField.Alliance, GridFilterMode.FilterTo);

        if (!pilotFilterFirst)
            _filter.ApplyPilotFilter(pilot, rows);

        Assert.Equal(new long[] { 1, 2 }, Visible(rows));
    }

    [Fact]
    public void NewFilter_StartsEmptyAfterAnotherWasFiltered()
    {
        var row = Row(1, corp: 10);
        _filter.Add(row, GridFilterField.Corporation, GridFilterMode.Ignore);
        _filter.ApplyPilotFilter(row, new[] { row });

        var next = new GridFilter(new PilotHoldState(), _ => false);

        Assert.True(next.IsVisible(row));
        Assert.False(next.IsPilotFilterActive);
        Assert.Equal(string.Empty, next.HeaderPrefix(ColumnIds.Corporation));
    }

    [Theory]
    [InlineData(Key.R, ModifierKeys.Control, true)]
    [InlineData(Key.R, ModifierKeys.None, false)]
    [InlineData(Key.R, ModifierKeys.Control | ModifierKeys.Shift, false)]
    [InlineData(Key.Q, ModifierKeys.Control, false)]
    public void ClearShortcut_IsCtrlR(Key key, ModifierKeys modifiers, bool expected)
    {
        Assert.Equal(expected, GridFilter.IsClearShortcut(key, modifiers));
    }

    [Fact]
    public void Clear_RemovesEveryFilterAndThePilotFilter()
    {
        var pilot = Row(1, corp: 10);
        var other = Row(2, corp: 20);
        _filter.Add(other, GridFilterField.Corporation, GridFilterMode.Ignore);
        _filter.ApplyPilotFilter(pilot, new[] { pilot, other });

        Assert.Equal(GridFilterClearing.FiltersAndPilotFilter, _filter.Clear());

        Assert.Equal(new long[] { 1, 2 }, Visible(pilot, other));
        Assert.Null(_hold.Filtered);
        Assert.Equal(string.Empty, _filter.HeaderPrefix(ColumnIds.Corporation));
        Assert.Equal(string.Empty, _filter.HeaderPrefix(ColumnIds.Pilot));
    }

    [Fact]
    public void Clear_ReportsWhatWasCleared()
    {
        Assert.Equal(GridFilterClearing.Nothing, _filter.Clear());

        _filter.Add(Row(1, corp: 10), GridFilterField.Corporation, GridFilterMode.Ignore);

        Assert.Equal(GridFilterClearing.Filters, _filter.Clear());
    }

    [Theory]
    [InlineData(GridFilterField.Corporation, ColumnIds.Corporation)]
    [InlineData(GridFilterField.Alliance, ColumnIds.Alliance)]
    [InlineData(GridFilterField.FactionWarfare, ColumnIds.FactionWarfare)]
    [InlineData(GridFilterField.GeneralStyle, ColumnIds.Style)]
    [InlineData(GridFilterField.RecentStyle, ColumnIds.Style)]
    public void HidingAFilteredColumn_ClearsEveryFilter(GridFilterField field, string columnId)
    {
        var pilot = Row(1, corp: 10, alliance: 5, faction: 500001, general: StyleClassification.Solo, recent: StyleClassification.Gang);
        _filter.Add(pilot, field, GridFilterMode.FilterTo);
        _filter.ApplyPilotFilter(pilot, new[] { pilot });

        Assert.Equal(GridFilterClearing.FiltersAndPilotFilter, _filter.ClearForHiddenColumns(new[] { columnId }));

        Assert.False(_filter.IsPilotFilterActive);
        Assert.Equal(string.Empty, _filter.HeaderPrefix(columnId));
    }

    [Fact]
    public void HidingThePilotColumnUnderPilotFilter_ClearsEveryFilter()
    {
        var pilot = Row(1);
        _filter.ApplyPilotFilter(pilot, new[] { pilot });

        Assert.Equal(GridFilterClearing.FiltersAndPilotFilter, _filter.ClearForHiddenColumns(new[] { ColumnIds.Pilot }));
    }

    [Fact]
    public void HidingAnUnfilteredColumn_KeepsTheFilters()
    {
        var row = Row(1, corp: 10);
        var other = Row(2, corp: 20);
        _filter.Add(row, GridFilterField.Corporation, GridFilterMode.FilterTo);

        Assert.Equal(GridFilterClearing.Nothing, _filter.ClearForHiddenColumns(new[] { ColumnIds.Alliance, ColumnIds.Threat }));

        Assert.Equal(new long[] { 1 }, Visible(row, other));
    }

    [Fact]
    public void NewScan_KeepsEveryFilterAndReleasesTheHold()
    {
        var pilot = Row(1, corp: 10, alliance: 5);
        _filter.Add(Row(9, corp: 30), GridFilterField.Corporation, GridFilterMode.Ignore);
        _filter.ApplyPilotFilter(pilot, new[] { pilot });
        _hold.ToggleHold(pilot);
        _hold.Hover(pilot);
        var newPilot = Row(1, corp: 10, alliance: 5);
        var scan = new[] { newPilot, Row(2, corp: 30, alliance: 5), Row(3, corp: 10), Row(4, corp: 40) };

        Assert.False(_filter.ApplyNewScan(scan));

        Assert.Equal(new long[] { 1, 3 }, Visible(scan));
        Assert.Null(_hold.Filtered);
        Assert.Null(_hold.Held);
        Assert.Null(_hold.Hovered);

        Assert.True(_filter.HoldFilteredPilot());
        Assert.Same(newPilot, _hold.Filtered);
    }

    [Fact]
    public void NewScanWithoutTheFilteredPilot_ClearsThePilotFilter()
    {
        var pilot = Row(1, corp: 10);
        _filter.ApplyPilotFilter(pilot, new[] { pilot });
        var scan = new[] { Row(2, corp: 20), Row(3, corp: 30) };

        Assert.True(_filter.ApplyNewScan(scan));

        Assert.False(_filter.IsPilotFilterActive);
        Assert.False(_filter.HoldFilteredPilot());
        Assert.Null(_hold.Filtered);
        Assert.Equal(new long[] { 2, 3 }, Visible(scan));
    }

    [Fact]
    public void NewScanWithoutTheFilteredPilot_KeepsTheOtherFilters()
    {
        var pilot = Row(1, corp: 10);
        _filter.Add(Row(9, corp: 20), GridFilterField.Corporation, GridFilterMode.Ignore);
        _filter.ApplyPilotFilter(pilot, new[] { pilot });
        var scan = new[] { Row(2, corp: 20), Row(3, corp: 30) };

        Assert.True(_filter.ApplyNewScan(scan));

        Assert.False(_filter.IsPilotFilterActive);
        Assert.False(_filter.HoldFilteredPilot());
        Assert.Null(_hold.RelationshipPilot);
        Assert.Equal(new long[] { 3 }, Visible(scan));
        Assert.Equal(string.Empty, _filter.HeaderPrefix(ColumnIds.Pilot));
        Assert.Equal("(I) ", _filter.HeaderPrefix(ColumnIds.Corporation));
    }

    [Fact]
    public void NewScanWithoutTheFilteredPilot_ClearsEveryFilterWhenTheKeptOnesLeaveNoRow()
    {
        var pilot = Row(1, corp: 10);
        _filter.Add(pilot, GridFilterField.Corporation, GridFilterMode.FilterTo);
        _filter.ApplyPilotFilter(pilot, new[] { pilot });
        var scan = new[] { Row(2, corp: 20), Row(3, corp: 30) };

        Assert.True(_filter.ApplyNewScan(scan));

        Assert.Equal(new long[] { 2, 3 }, Visible(scan));
        Assert.Equal(string.Empty, _filter.HeaderPrefix(ColumnIds.Corporation));
    }

    [Fact]
    public void NewScanWithNoRowLeftByTheKeptFilters_ClearsEveryFilter()
    {
        _filter.Add(Row(1, corp: 10), GridFilterField.Corporation, GridFilterMode.FilterTo);
        var scan = new[] { Row(2, corp: 20), Row(3, corp: 30) };

        Assert.True(_filter.ApplyNewScan(scan));

        Assert.Equal(new long[] { 2, 3 }, Visible(scan));
        Assert.Equal(string.Empty, _filter.HeaderPrefix(ColumnIds.Corporation));
    }

    [Fact]
    public void NewScanWithoutFilters_ReleasesTheHoldAndReportsNothingCleared()
    {
        _hold.ToggleHold(Row(1));

        Assert.False(_filter.ApplyNewScan(new[] { Row(2) }));

        Assert.Null(_hold.Held);
    }
}
