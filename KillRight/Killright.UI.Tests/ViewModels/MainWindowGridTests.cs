using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Killright.UI.UiState;
using Killright.UI.ViewModels;
using Xunit;

namespace Killright.UI.Tests.ViewModels;

[Collection(SharedApplicationResourcesCollection.Name)]
public sealed class MainWindowGridTests
{
    [Fact]
    public void MainWindow_MinimumSizeComesFromTheWindowLimits() => UiTestHost.Run(host =>
    {
        var window = host.CreateMainWindow();

        Assert.Equal(WindowLimits.MinimumWidth, window.MinWidth);
        Assert.Equal(WindowLimits.MinimumHeight, window.MinHeight);
    });

    [Fact]
    public void GroupAndRelationshipColumns_CannotBeSortedAndNameNoSortPath() => UiTestHost.Run(host =>
    {
        var window = host.CreateMainWindow();

        foreach (var column in new DataGridColumn[] { window.ColumnGroup, window.ColumnRelationship })
        {
            Assert.False(column.CanUserSort);
            Assert.Same(DependencyProperty.UnsetValue, column.ReadLocalValue(DataGridColumn.SortMemberPathProperty));
        }
    });

    [Fact]
    public void SortableColumns_SortOnSortKeyPropertiesOfTheRow() => UiTestHost.Run(host =>
    {
        var window = host.CreateMainWindow();
        var expected = new Dictionary<DataGridColumn, string>
        {
            [window.ColumnThreat] = nameof(PilotReportRow.ThreatSortKey),
            [window.ColumnSecurityStatus] = nameof(PilotReportRow.SecuritySortKey),
            [window.ColumnWeek] = nameof(PilotReportRow.WeekSortKey),
            [window.ColumnLastActive] = nameof(PilotReportRow.LastKillSortKey),
        };
        var explicitPaths = window.PilotGrid.Columns
            .Where(column => column.ReadLocalValue(DataGridColumn.SortMemberPathProperty) != DependencyProperty.UnsetValue)
            .ToDictionary(column => column, column => column.SortMemberPath);

        Assert.Equal(expected.Count, explicitPaths.Count);

        foreach (var (column, path) in expected)
        {
            Assert.Equal(path, explicitPaths[column]);
            Assert.True(column.CanUserSort);
        }
    });

    [Fact]
    public void ColumnHeaders_AreBold_AndTheGroupHeaderUsesTheUnalignedBaseStyle() => UiTestHost.Run(host =>
    {
        var window = host.CreateMainWindow();

        foreach (var column in window.PilotGrid.Columns)
        {
            var weights = Chain(column.HeaderStyle)
                .SelectMany(style => style.Setters.OfType<Setter>())
                .Where(setter => setter.Property == Control.FontWeightProperty)
                .Select(setter => setter.Value);

            Assert.Equal(FontWeights.Bold, weights.First());
        }

        Assert.Same(window.Resources["ColumnHeaderStyle"], window.ColumnGroup.HeaderStyle.BasedOn);
    });

    [Fact]
    public void PilotCellCtrlLeftClick_HoldsThatPilotAndASecondClickReleasesIt() => UiTestHost.Run(host =>
    {
        var row = new PilotReportRow { CharacterId = 1, InputName = "Alpha", Pilot = "Alpha" };
        var window = host.ShowMainWindow(row);
        var cell = UiTestHost.Cell(window, row, window.ColumnPilot);
        var hold = UiTestHost.Field<PilotHoldState>(window, "_hold")!;

        UiTestHost.WithControlKeyDown(() => UiTestHost.Click(cell, MouseButton.Left, UIElement.PreviewMouseDownEvent));

        Assert.Same(row, hold.Held);

        UiTestHost.WithControlKeyDown(() => UiTestHost.Click(cell, MouseButton.Left, UIElement.PreviewMouseDownEvent));

        Assert.Null(hold.Held);
    });

    private static IEnumerable<System.Windows.Style> Chain(System.Windows.Style? style)
    {
        for (; style is not null; style = style.BasedOn)
            yield return style;
    }
}
