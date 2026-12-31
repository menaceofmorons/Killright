using Killright.UI.UiState;
using Xunit;

namespace Killright.UI.Tests.UiState;

public sealed class PilotGridColumnsTests
{
    [Fact]
    public void DefaultColumns_AreTheDesignColumnsInOrder()
    {
        Assert.Equal(
            new[]
            {
                ColumnIds.Threat,
                ColumnIds.Pilot,
                ColumnIds.Relationship,
                ColumnIds.Style,
                ColumnIds.SecurityStatus,
                ColumnIds.Week,
                ColumnIds.Group,
                ColumnIds.Corporation,
                ColumnIds.Alliance,
                ColumnIds.FactionWarfare,
                ColumnIds.LastActive,
                ColumnIds.Notes
            },
            UiStateDefaults.DefaultColumns.OrderBy(column => column.DisplayIndex).Select(column => column.Id));
    }
}
