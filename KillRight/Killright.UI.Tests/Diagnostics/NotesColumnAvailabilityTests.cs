using Killright.UI.Diagnostics;
using Killright.UI.UiState;
using Xunit;

namespace Killright.UI.Tests.Diagnostics;

public sealed class NotesColumnAvailabilityTests
{
    private static readonly UiStateModel SavedRevealedWithNotesChecked = new()
    {
        DeveloperTabRevealed = true,
        Columns = UiStateDefaults.DefaultColumns
            .Select(column => column.Id == ColumnIds.Notes ? column with { Visible = true } : column)
            .ToList()
    };

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NotesColumn_IsListedAndShownOnlyWithTheFile(bool present)
    {
        var flag = new DeveloperFlag("folder", _ => present);
        var revealed = flag.IsRevealed(SavedRevealedWithNotesChecked);

        var listed = UiStateDefaults.ListedColumns(SavedRevealedWithNotesChecked.Columns, revealed);
        var notes = SavedRevealedWithNotesChecked.Columns.Single(column => column.Id == ColumnIds.Notes);

        Assert.Equal(present, listed.Any(column => column.Id == ColumnIds.Notes));
        Assert.Equal(present, UiStateDefaults.IsEffectivelyVisible(notes, revealed));
    }

    [Fact]
    public void ListedColumns_KeepsDisplayOrderAndDropsUnknownIds()
    {
        ColumnState[] columns =
        [
            new() { Id = ColumnIds.Pilot, DisplayIndex = 1 },
            new() { Id = "NotAColumn", DisplayIndex = 2 },
            new() { Id = ColumnIds.Threat, DisplayIndex = 0 }
        ];

        var listed = UiStateDefaults.ListedColumns(columns, developerTabRevealed: false);

        Assert.Equal([ColumnIds.Threat, ColumnIds.Pilot], listed.Select(column => column.Id));
    }
}
