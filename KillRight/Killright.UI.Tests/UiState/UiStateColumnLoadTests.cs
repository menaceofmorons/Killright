using System.IO;
using Killright.UI.UiState;
using Xunit;

namespace Killright.UI.Tests.UiState;

public sealed class UiStateColumnLoadTests
{
    private const string FileWithRemovedColumn = """
        {
          "version": 2,
          "alwaysOnTop": false,
          "backgroundOpacityPercent": 70,
          "columns": [
            { "id": "Pilot", "displayIndex": 0, "width": 190, "visible": true },
            { "id": "Verify", "displayIndex": 1, "width": 70, "visible": true },
            { "id": "Corporation", "displayIndex": 2, "width": 150, "visible": false },
            { "id": "Threat", "displayIndex": 3, "width": 90, "visible": true, "shortTitle": true }
          ],
          "userDefault": {
            "columns": [
              { "id": "Threat", "displayIndex": 0, "width": 80, "visible": true },
              { "id": "Verify", "displayIndex": 1, "width": 70, "visible": true },
              { "id": "Pilot", "displayIndex": 2, "width": 200, "visible": true }
            ]
          }
        }
        """;

    [Fact]
    public void Load_SavedColumnsNameRemovedColumn_LoadsTheOtherColumnsInOrder()
    {
        WithStateFile(path =>
        {
            var store = new UiStateStore(path);

            Assert.False(store.WasCorruptOnLoad);
            Assert.False(store.Current.AlwaysOnTop);
            Assert.Equal(70, store.Current.BackgroundOpacityPercent);
            var columns = store.Current.Columns.OrderBy(column => column.DisplayIndex).ToList();
            Assert.DoesNotContain(columns, column => column.Id == "Verify");
            Assert.Equal(UiStateDefaults.DefaultColumns.Count, columns.Count);
            Assert.Equal(
                new[]
                {
                    (ColumnIds.Pilot, 190d, true, false),
                    (ColumnIds.Corporation, 150d, false, false),
                    (ColumnIds.Threat, 90d, true, true)
                },
                columns.Take(3).Select(column => (column.Id, column.Width, column.Visible, column.ShortTitle)));
        });
    }

    [Fact]
    public void ResetMine_UserDefaultNamesRemovedColumn_RestoresTheOtherColumnsInOrder()
    {
        WithStateFile(path =>
        {
            var store = new UiStateStore(path);

            Assert.False(store.WasCorruptOnLoad);
            var restored = UserDefaultManager.ApplyTo(store.Current, store.Current.UserDefault!, 0, 0, 1920, 1080);

            var columns = restored.Columns.OrderBy(column => column.DisplayIndex).ToList();
            Assert.DoesNotContain(columns, column => column.Id == "Verify");
            Assert.Equal(UiStateDefaults.DefaultColumns.Count, columns.Count);
            Assert.Equal(
                new[] { (ColumnIds.Threat, 80d), (ColumnIds.Pilot, 200d) },
                columns.Take(2).Select(column => (column.Id, column.Width)));
        });
    }

    private static void WithStateFile(Action<string> assert)
    {
        var path = Path.Combine(Path.GetTempPath(), $"ui-state-{Guid.NewGuid():N}.json");

        try
        {
            File.WriteAllText(path, FileWithRemovedColumn);
            assert(path);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
