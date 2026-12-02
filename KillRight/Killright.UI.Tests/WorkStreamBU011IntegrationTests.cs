using System.IO;
using Killright.UI.UiState;
using Killright.UI.ViewModels;
using Xunit;

namespace Killright.UI.Tests;

public sealed class WorkStreamBU011IntegrationTests
{
    private static string NewStatePath() => Path.Combine(Path.GetTempPath(), $"ui-state-{Guid.NewGuid():N}.json");

    private static UiStateModel Apply(UiStateModel state, UserDefaultSnapshot snapshot) =>
        UserDefaultManager.ApplyTo(state, snapshot, 0, 0, 3000, 2000);

    private static bool ShortOf(UiStateModel state, string id) => state.Columns.Single(column => column.Id == id).ShortTitle;

    private static PilotReportRow Row(long id, long? corp = null, long? alliance = null) =>
        new() { CharacterId = id, Pilot = $"Pilot {id}", CorporationId = corp, AllianceId = alliance };

    private static string HeaderText(GridFilterState filters, UiStateModel state, string columnId) =>
        ColumnTitles.Header(columnId, ShortOf(state, columnId), filters.HeaderPrefix(columnId));

    [Fact]
    public void OneFile_HoldsOpacityShortTitlesAndTheUserDefaultTogether()
    {
        var path = NewStatePath();
        try
        {
            var store = new UiStateStore(path);
            var edited = store.Current with
            {
                BackgroundOpacityPercent = 35,
                Columns = ColumnShortTitleEditor.SetOne(store.Current.Columns, ColumnIds.Group, true)
            };
            store.Commit(edited with { UserDefault = UserDefaultManager.CaptureFrom(edited) });

            var loaded = UiStateLoader.LoadOrDefault(path);

            Assert.False(loaded.WasCorrupt);
            Assert.Equal(35, loaded.State.BackgroundOpacityPercent);
            Assert.True(ShortOf(loaded.State, ColumnIds.Group));
            Assert.Equal(35, loaded.State.UserDefault!.BackgroundOpacityPercent);
            Assert.True(loaded.State.UserDefault.Columns.Single(column => column.Id == ColumnIds.Group).ShortTitle);

            var text = File.ReadAllText(path);
            Assert.Contains("backgroundOpacityPercent", text);
            Assert.Contains("shortTitle", text);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void HeaderRightClickPersistsWithoutOk_AndKeepsTheCommittedOpacity()
    {
        var path = NewStatePath();
        try
        {
            var store = new UiStateStore(path);
            store.Commit(store.Current with { BackgroundOpacityPercent = 40 });

            var updated = store.Current.Columns
                .Select(column => column.Id == ColumnIds.Week ? column with { ShortTitle = true } : column)
                .ToList();
            store.UpdateColumns(updated);
            store.SaveNow();

            var loaded = UiStateLoader.LoadOrDefault(path);

            Assert.True(ShortOf(loaded.State, ColumnIds.Week));
            Assert.Equal(40, loaded.State.BackgroundOpacityPercent);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void ColumnsTabOpensOnHeaderMenuChoices_AndOkKeepsBoth()
    {
        var path = NewStatePath();
        try
        {
            var store = new UiStateStore(path);
            store.UpdateColumns(store.Current.Columns.Select(column => column.Id == ColumnIds.Week ? column with { ShortTitle = true } : column).ToList());

            var working = store.Current with
            {
                BackgroundOpacityPercent = 60,
                Columns = ColumnShortTitleEditor.SetOne(store.Current.Columns, ColumnIds.Corporation, true)
            };
            store.Commit(working);

            var loaded = UiStateLoader.LoadOrDefault(path);

            Assert.True(ShortOf(loaded.State, ColumnIds.Week));
            Assert.True(ShortOf(loaded.State, ColumnIds.Corporation));
            Assert.Equal(60, loaded.State.BackgroundOpacityPercent);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void CancelledPreview_LeavesStoreAndFileUntouched()
    {
        var path = NewStatePath();
        try
        {
            var store = new UiStateStore(path);
            store.Commit(store.Current with { BackgroundOpacityPercent = 55 });
            var committed = store.Current;
            var fileBefore = File.ReadAllText(path);
            var applied = new List<int>();
            var preview = new BackgroundOpacityPreview(applied.Add, () => store.Current.BackgroundOpacityPercent);

            preview.Preview(20);
            preview.Preview(80);
            preview.Revert();

            Assert.Equal(new[] { 20, 80, 55 }, applied);
            Assert.Same(committed, store.Current);
            Assert.Equal(55, store.Current.BackgroundOpacityPercent);
            Assert.Equal(fileBefore, File.ReadAllText(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void SaveResetMineAndResetSystem_CoverOpacityAndShortTitlesTogether()
    {
        var saved = new UiStateModel
        {
            BackgroundOpacityPercent = 45,
            Columns = ColumnShortTitleEditor.SetOne(UiStateDefaults.DefaultColumns, ColumnIds.Alliance, true)
        };
        saved = saved with { UserDefault = UserDefaultManager.CaptureFrom(saved) };
        var changed = saved with
        {
            BackgroundOpacityPercent = 15,
            Columns = ColumnShortTitleEditor.SetAll(saved.Columns, true)
        };

        var mine = Apply(changed, saved.UserDefault!);

        Assert.Equal(45, mine.BackgroundOpacityPercent);
        Assert.True(ShortOf(mine, ColumnIds.Alliance));
        Assert.Equal(1, mine.Columns.Count(column => column.ShortTitle));

        var system = changed with
        {
            BackgroundOpacityPercent = BackgroundOpacityModel.Default,
            Columns = UiStateDefaults.DefaultColumns
        };

        Assert.Equal(100, system.BackgroundOpacityPercent);
        Assert.All(system.Columns, column => Assert.False(column.ShortTitle));
        Assert.NotNull(system.UserDefault);
    }

    [Fact]
    public void FileFromBeta1WithNeitherField_LoadsAtDefaultsAndItsUserDefaultToo()
    {
        var path = NewStatePath();
        try
        {
            File.WriteAllText(
                path,
                "{ \"version\": 2, \"columns\": [ { \"id\": \"pilot\", \"displayIndex\": 0, \"width\": 150, \"visible\": true } ], \"userDefault\": { \"windowWidth\": 700, \"columns\": [ { \"id\": \"pilot\", \"displayIndex\": 0, \"width\": 150, \"visible\": true } ] } }");

            var store = new UiStateStore(path);
            var restored = Apply(store.Current, store.Current.UserDefault!);

            Assert.False(store.WasCorruptOnLoad);
            Assert.Equal(100, store.Current.BackgroundOpacityPercent);
            Assert.All(store.Current.Columns, column => Assert.False(column.ShortTitle));
            Assert.Equal(100, restored.BackgroundOpacityPercent);
            Assert.All(restored.Columns, column => Assert.False(column.ShortTitle));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void WrongTypedShortTitle_IsReportedCorruptAndStartsAtDefaults()
    {
        var path = NewStatePath();
        try
        {
            File.WriteAllText(path, "{ \"columns\": [ { \"id\": \"pilot\", \"shortTitle\": \"yes\" } ] }");

            var store = new UiStateStore(path);

            Assert.True(store.WasCorruptOnLoad);
            Assert.Equal(100, store.Current.BackgroundOpacityPercent);
            Assert.All(store.Current.Columns, column => Assert.False(column.ShortTitle));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void RetainedFilters_ShowTheirMarkerBeforeTheShortTitle()
    {
        var state = new UiStateModel { Columns = ColumnShortTitleEditor.SetAll(UiStateDefaults.DefaultColumns, true) };
        var filters = new GridFilterState();
        var first = new[] { Row(1, corp: 10, alliance: 5), Row(2, corp: 20, alliance: 5) };
        filters.Add(first[0], GridFilterField.Corporation, GridFilterMode.Ignore);
        filters.Add(first[0], GridFilterField.Alliance, GridFilterMode.FilterTo);
        filters.ApplyPilotFilter(first[1], first, _ => false);

        var second = new[] { Row(2, corp: 20, alliance: 5), Row(3, corp: 30, alliance: 5) };

        Assert.True(filters.RetainForNewScan(second, _ => false));
        Assert.Equal("(I) C", HeaderText(filters, state, ColumnIds.Corporation));
        Assert.Equal("(F) A", HeaderText(filters, state, ColumnIds.Alliance));
        Assert.Equal("(F) P", HeaderText(filters, state, ColumnIds.Pilot));
        Assert.Equal("G", HeaderText(filters, state, ColumnIds.Group));
    }

    [Fact]
    public void RetainedFilters_ShowTheirMarkerBeforeTheFullTitle()
    {
        var state = new UiStateModel();
        var filters = new GridFilterState();
        var first = new[] { Row(1, corp: 10), Row(2, corp: 20) };
        filters.Add(first[0], GridFilterField.Corporation, GridFilterMode.Ignore);

        Assert.True(filters.RetainForNewScan(new[] { Row(3, corp: 20) }, _ => false));
        Assert.Equal("(I) " + ColumnTitles.FullTitle(ColumnIds.Corporation), HeaderText(filters, state, ColumnIds.Corporation));
    }

    [Fact]
    public void FiltersClearedByTheScanRule_DropTheirMarkersAndKeepTheShortTitle()
    {
        var state = new UiStateModel { Columns = ColumnShortTitleEditor.SetOne(UiStateDefaults.DefaultColumns, ColumnIds.Corporation, true) };
        var filters = new GridFilterState();
        var first = new[] { Row(1, corp: 10), Row(2, corp: 20) };
        filters.Add(first[0], GridFilterField.Corporation, GridFilterMode.FilterTo);

        Assert.False(filters.RetainForNewScan(new[] { Row(5, corp: 99) }, _ => false));
        Assert.Equal("C", HeaderText(filters, state, ColumnIds.Corporation));
    }

    [Fact]
    public void CtrlRClear_DropsEveryMarkerWithoutChangingTitles()
    {
        var state = new UiStateModel { Columns = ColumnShortTitleEditor.SetAll(UiStateDefaults.DefaultColumns, true) };
        var filters = new GridFilterState();
        var rows = new[] { Row(1, corp: 10, alliance: 5), Row(2, corp: 20, alliance: 6) };
        filters.Add(rows[0], GridFilterField.Corporation, GridFilterMode.Ignore);
        filters.ApplyPilotFilter(rows[1], rows, _ => false);

        filters.Clear();

        Assert.Equal("C", HeaderText(filters, state, ColumnIds.Corporation));
        Assert.Equal("P", HeaderText(filters, state, ColumnIds.Pilot));
    }

    [Fact]
    public void ShortTitleChoice_SurvivesColumnReconciliationAndHiding()
    {
        var columns = ColumnShortTitleEditor.SetOne(UiStateDefaults.DefaultColumns, ColumnIds.Corporation, true)
            .Select(column => column.Id == ColumnIds.Corporation ? column with { Visible = false } : column)
            .ToList();

        var reconciled = UiStateDefaults.ReconcileColumns(columns);

        Assert.True(reconciled.Single(column => column.Id == ColumnIds.Corporation).ShortTitle);
    }
}
