using Killright.UI.UiState;
using Xunit;

namespace Killright.UI.Tests.UiState;

public sealed class ShortTitleColumnsTabTests
{
    private static bool ShortOf(IReadOnlyList<ColumnState> columns, string id) => columns.Single(column => column.Id == id).ShortTitle;

    [Fact]
    public void SetOne_ChangesOnlyThatColumnAndLeavesTheSourceUntouched()
    {
        var source = UiStateDefaults.DefaultColumns;

        var result = ColumnShortTitleEditor.SetOne(source, ColumnIds.Group, true);

        Assert.True(ShortOf(result, ColumnIds.Group));
        Assert.Equal(1, result.Count(column => column.ShortTitle));
        Assert.All(source, column => Assert.False(column.ShortTitle));
    }

    [Fact]
    public void SetOne_IgnoresAColumnWithoutAShortTitle()
    {
        var source = UiStateDefaults.DefaultColumns
            .Append(new ColumnState { Id = "RemovedColumn", DisplayIndex = 99 })
            .ToList();

        var result = ColumnShortTitleEditor.SetOne(source, "RemovedColumn", true);

        Assert.False(ShortOf(result, "RemovedColumn"));
    }

    [Fact]
    public void SetAll_ShortAndFull_SwitchEveryColumnWithAShortTitle()
    {
        var allShort = ColumnShortTitleEditor.SetAll(UiStateDefaults.DefaultColumns, true);

        Assert.All(allShort, column => Assert.True(column.ShortTitle));

        var allFull = ColumnShortTitleEditor.SetAll(allShort, false);

        Assert.All(allFull, column => Assert.False(column.ShortTitle));
    }

    [Fact]
    public void SetAll_KeepsVisibilityOrderAndWidth()
    {
        var source = UiStateDefaults.DefaultColumns.Select(column => column with { Width = 123, Visible = column.Id == ColumnIds.Pilot }).ToList();

        var result = ColumnShortTitleEditor.SetAll(source, true);

        Assert.Equal(source.Select(column => (column.Id, column.DisplayIndex, column.Width, column.Visible)), result.Select(column => (column.Id, column.DisplayIndex, column.Width, column.Visible)));
    }

    [Fact]
    public void SaveThenResetMine_RestoresTheSavedShortTitles()
    {
        var edited = new UiStateModel { Columns = ColumnShortTitleEditor.SetOne(UiStateDefaults.DefaultColumns, ColumnIds.Corporation, true) };
        var saved = edited with { UserDefault = UserDefaultManager.CaptureFrom(edited) };
        var changed = saved with { Columns = ColumnShortTitleEditor.SetAll(saved.Columns, true) };

        var restored = UserDefaultManager.ApplyTo(changed, saved.UserDefault!, 0, 0, 1920, 1080);

        Assert.True(ShortOf(restored.Columns, ColumnIds.Corporation));
        Assert.Equal(1, restored.Columns.Count(column => column.ShortTitle));
    }

    [Fact]
    public void DefaultSavedWithoutShortField_RestoresEveryColumnFull()
    {
        var legacyColumns = UiStateDefaults.DefaultColumns.Select(column => column with { ShortTitle = false }).ToList();
        var snapshot = new UserDefaultSnapshot { Columns = legacyColumns };

        var restored = UserDefaultManager.ApplyTo(new UiStateModel(), snapshot, 0, 0, 1920, 1080);

        Assert.All(restored.Columns, column => Assert.False(column.ShortTitle));
    }

    [Fact]
    public void ResetSystemColumns_AreAllFull()
    {
        Assert.All(UiStateDefaults.DefaultColumns, column => Assert.False(column.ShortTitle));
    }

    [Fact]
    public void ColumnsTabAndHeaderMenu_ShareTheColumnStateShortTitleFlag()
    {
        var fromTab = ColumnShortTitleEditor.SetOne(UiStateDefaults.DefaultColumns, ColumnIds.Week, true);
        var fromHeader = UiStateDefaults.DefaultColumns
            .Select(column => column.Id == ColumnIds.Week ? column with { ShortTitle = true } : column)
            .ToList();

        Assert.Equal(fromHeader, fromTab);
    }
}
