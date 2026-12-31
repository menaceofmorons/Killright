using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Killright.Core.InfoSheet;
using Killright.UI.InfoSheet;
using Killright.UI.Resources;
using Killright.UI.ViewModels;
using Xunit;

namespace Killright.UI.Tests.InfoSheet;

[Collection(SharedApplicationResourcesCollection.Name)]
public sealed class InfoSheetDismissalTests
{
    private const string InfoSheetField = "_infoSheet";

    [Fact]
    public void PilotCellRightClick_IsHandled_AndTheSheetOpensAfterTheMouseUp() => UiTestHost.Run(host =>
    {
        var row = Row(1, "Alpha");
        var window = host.ShowMainWindow(row);

        var click = UiTestHost.Click(
            UiTestHost.Cell(window, row, window.ColumnPilot), MouseButton.Right, UIElement.PreviewMouseUpEvent);

        Assert.True(click.Handled);
        Assert.Null(Sheet(window));

        UiTestHost.Pump(DispatcherPriority.Background);

        Assert.NotNull(Sheet(window));
        Sheet(window)!.Close();
    });

    [Fact]
    public void PilotCellCtrlRightClick_AppliesThePilotFilterAndOpensNoSheet() => UiTestHost.Run(host =>
    {
        var row = Row(1, "Alpha");
        var window = host.ShowMainWindow(row, Row(2, "Bravo"));
        var cell = UiTestHost.Cell(window, row, window.ColumnPilot);

        UiTestHost.WithControlKeyDown(() =>
            Assert.True(UiTestHost.Click(cell, MouseButton.Right, UIElement.PreviewMouseUpEvent).Handled));
        UiTestHost.Pump(DispatcherPriority.Background);

        Assert.Same(row, Assert.Single(window.PilotGrid.Items.Cast<PilotReportRow>()));
        Assert.StartsWith("(F)", (string)window.ColumnPilot.Header);
        Assert.Null(Sheet(window));
    });

    [Fact]
    public void SheetDeactivation_IsIgnoredUntilTheSheetHasRenderedAndIsIdle_ThenClosesItDeferred() => UiTestHost.Run(host =>
    {
        var sheet = host.Track(NewSheet());
        var closed = false;
        sheet.Closed += (_, _) => closed = true;
        sheet.Show();

        Deactivate(sheet);
        UiTestHost.Pump(DispatcherPriority.Background);

        Assert.False(closed);

        UiTestHost.Pump();
        Deactivate(sheet);

        Assert.False(closed);

        UiTestHost.WaitFor(() => closed);
    });

    [Fact]
    public void ClosingASheet_ClearsTheWindowReferenceOnlyWhenItIsThatSheet() => UiTestHost.Run(host =>
    {
        var row = Row(1, "Alpha");
        var window = host.ShowMainWindow(row);

        var first = Open(window, row);
        first.Close();

        Assert.Null(Sheet(window));

        var second = Open(window, row);
        var replacement = host.Track(NewSheet());
        UiTestHost.SetField(window, InfoSheetField, replacement);
        second.Close();

        Assert.Same(replacement, Sheet(window));
    });

    private static InfoSheetWindow Open(MainWindow window, PilotReportRow row)
    {
        UiTestHost.Click(UiTestHost.Cell(window, row, window.ColumnPilot), MouseButton.Right, UIElement.PreviewMouseUpEvent);
        UiTestHost.Pump(DispatcherPriority.Background);
        var sheet = Sheet(window);
        Assert.NotNull(sheet);

        return sheet!;
    }

    private static InfoSheetWindow? Sheet(MainWindow window) => UiTestHost.Field<InfoSheetWindow>(window, InfoSheetField);

    private static void Deactivate(Window window) =>
        typeof(Window)
            .GetMethod("OnDeactivated", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .Invoke(window, new object[] { EventArgs.Empty });

    private static InfoSheetWindow NewSheet() => new(new InfoSheetViewModel(
        Row(1, "Alpha"),
        false,
        _ => Task.FromResult<InfoSheetTotals?>(null),
        _ => Task.FromResult<DateOnly?>(null),
        _ => Task.FromResult<PilotLastActivitySummary?>(null)))
    {
        ShowActivated = false
    };

    private static PilotReportRow Row(long id, string name) => new() { CharacterId = id, InputName = name, Pilot = name };
}
