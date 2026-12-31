using System.Net;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Killright.Core.Engine;
using Killright.Core.Models;
using Killright.Core.Scan;
using Killright.Integration.Esi;
using Killright.Shared;
using Killright.Shared.Diagnostics;
using Killright.UI.Diagnostics;
using Killright.UI.InfoSheet;
using Killright.UI.MenuModal;
using Killright.UI.Resources;
using Killright.UI.UiState;
using Killright.UI.ViewModels;
using Xunit;

namespace Killright.UI.Tests;

[Collection(SharedApplicationResourcesCollection.Name)]
public sealed class WorkStream23IntegrationTests
{
    private const string RemovedColumnId = "Verify";

    [Fact]
    public void FirstRun_MainWindowOpensAtTheDefaultSizeCentredOnTheWorkArea() => UiTestHost.Run(host =>
    {
        var window = host.CreateMainWindow();
        var workArea = SystemParameters.WorkArea;

        Assert.Equal(720, window.Width);
        Assert.Equal(360, window.Height);
        Assert.Equal(workArea.Left + ((workArea.Width - 720) / 2), window.Left, 3);
        Assert.Equal(workArea.Top + ((workArea.Height - 360) / 2), window.Top, 3);
        Assert.Equal(Visibility.Collapsed, window.ColumnNotes.Visibility);
    });

    [Fact]
    public void WithoutTheFlag_ASavedRevealedStateFromTheLastBuildShowsNoDeveloperItem() => UiTestHost.Run(host =>
    {
        LoadRevealedStateFromTheLastBuild(host);
        var row = Row(1, "Alpha", 10);
        row.Notes = "engine";

        var window = host.ShowMainWindow(row);
        var menu = ShowMenu(host, window);
        var developerTab = Element<TabItem>(menu, "DeveloperTabItem");

        Assert.Equal(Visibility.Collapsed, window.ColumnNotes.Visibility);
        Assert.Equal(Visibility.Visible, window.ColumnSecurityStatus.Visibility);
        Assert.Equal(Visibility.Collapsed, developerTab.Visibility);
        Assert.Null(developerTab.Content);
        Assert.DoesNotContain(UiText.ColumnsLabelNotes, ListedColumnLabels(menu));

        UiTestHost.WithControlShiftKeysDown(() => UiTestHost.Press(menu, Key.D));

        Assert.Equal(Visibility.Collapsed, developerTab.Visibility);
        Assert.Equal(Visibility.Collapsed, window.ColumnNotes.Visibility);

        menu.Close();

        Assert.Equal(Visibility.Collapsed, OpenInfoSheetAndWaitForLoad(host, window, row).DeveloperFieldsVisibility);
    });

    [Fact]
    public void WithTheFlag_ASavedRevealedStateShowsTheDeveloperItemsAndTheShortcutHidesThem() => UiTestHost.Run(host =>
    {
        LoadRevealedStateFromTheLastBuild(host);
        var row = Row(1, "Alpha", 10);
        row.Notes = "engine";

        var window = host.ShowMainWindow(row);

        Assert.Equal(Visibility.Visible, window.ColumnNotes.Visibility);
        Assert.Equal(Visibility.Visible, OpenInfoSheetAndWaitForLoad(host, window, row).DeveloperFieldsVisibility);

        var menu = ShowMenu(host, window);
        var developerTab = Element<TabItem>(menu, "DeveloperTabItem");

        Assert.Equal(Visibility.Visible, developerTab.Visibility);
        Assert.IsType<DiagnosticsView>(developerTab.Content);
        Assert.Contains(UiText.ColumnsLabelNotes, ListedColumnLabels(menu));

        UiTestHost.WithControlShiftKeysDown(() => UiTestHost.Press(menu, Key.D));

        Assert.Equal(Visibility.Collapsed, developerTab.Visibility);
        Assert.Equal(Visibility.Collapsed, window.ColumnNotes.Visibility);
        Assert.DoesNotContain(UiText.ColumnsLabelNotes, ListedColumnLabels(menu));
    }, developer: true);

    [Fact]
    public void PilotFilterAndCtrlR_ReplaceTheHighlightAndRestoreTheGrid() => UiTestHost.Run(host =>
    {
        var alpha = Row(1, "Alpha", 10);
        var bravo = Row(2, "Bravo", 10);
        var charlie = Row(3, "Charlie", 30);
        var delta = Row(4, "Delta", 40);
        IReadOnlyList<PilotRelationship> link = [new PilotRelationship(1, 3, default, 7, 50, null, null, null)];
        alpha.GroupRelationships = link;
        charlie.GroupRelationships = link;
        var rows = new[] { alpha, bravo, charlie, delta };
        var window = host.ShowMainWindow(rows);
        var hold = UiTestHost.Field<PilotHoldState>(window, "_hold")!;

        CtrlLeftClick(window, delta);

        Assert.True(delta.HasHighlight);

        CtrlRightClick(window, alpha);

        Assert.Equal(new[] { alpha, bravo, charlie }, Shown(window));
        Assert.StartsWith("(F)", (string)window.ColumnPilot.Header);
        Assert.All(rows, row => Assert.False(row.HasHighlight || row.IsHighlightShowing));
        Assert.Equal("7", charlie.RelationshipStrengthDisplay);
        Assert.Equal(UiText.PlaceholderDash, bravo.RelationshipStrengthDisplay);

        UiTestHost.WithControlKeyDown(() => UiTestHost.Press(window, Key.R));

        Assert.Equal(rows, Shown(window));
        Assert.DoesNotContain("(F)", (string)window.ColumnPilot.Header);
        Assert.Null(hold.Held);
        Assert.All(rows, row => Assert.False(row.HasHighlight || row.IsHighlightShowing));
        Assert.Equal(UiText.PlaceholderDash, charlie.RelationshipStrengthDisplay);
    });

    [Fact]
    public void HidingAFilteredColumn_ClearsTheFilterAndItsHeaderMarker() => UiTestHost.Run(host =>
    {
        var alpha = Row(1, "Alpha", 10);
        var charlie = Row(3, "Charlie", 30);
        var window = host.ShowMainWindow(alpha, charlie);
        var cell = UiTestHost.Cell(window, alpha, window.ColumnCorporation);

        UiTestHost.Click(cell, MouseButton.Right, UIElement.PreviewMouseUpEvent);
        var filterTo = cell.ContextMenu!.Items.OfType<MenuItem>().Single(item => Equals(item.Header, UiText.GridFilterMenuFilterTo));
        filterTo.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        cell.ContextMenu.IsOpen = false;

        Assert.Equal(new[] { alpha }, Shown(window));
        Assert.StartsWith("(F)", (string)window.ColumnCorporation.Header);

        window.ApplyPreviewColumns(App.UiState.Current with
        {
            Columns = App.UiState.Current.Columns
                .Select(column => column.Id == ColumnIds.Corporation ? column with { Visible = false } : column)
                .ToList()
        });

        Assert.Equal(new[] { alpha, charlie }, Shown(window));
        Assert.DoesNotContain("(F)", (string)window.ColumnCorporation.Header);
    });

    [Fact]
    public void ANewScanWithoutTheFilteredPilot_ClearsThePilotFilterAndTintsTheNewPilot() => UiTestHost.Run(host =>
    {
        var window = host.ShowMainWindow();
        ApplyScan(window, (1, "Alpha"), (2, "Bravo"), (3, "Charlie"));
        CtrlRightClick(window, window.Pilots.Single(row => row.CharacterId == 2));

        Assert.StartsWith("(F)", (string)window.ColumnPilot.Header);
        Assert.Single(Shown(window));

        ApplyScan(window, (1, "Alpha"), (3, "Charlie"), (5, "Echo"));

        Assert.Equal(3, Shown(window).Length);
        Assert.DoesNotContain("(F)", (string)window.ColumnPilot.Header);
        Assert.Null(UiTestHost.Field<PilotHoldState>(window, "_hold")!.RelationshipPilot);
        Assert.Equal(
            new[] { RowBackgroundKind.None, RowBackgroundKind.None, RowBackgroundKind.NewPilot },
            window.Pilots.Select(row => row.RowBackgroundKind).ToArray());
    });

    [Fact]
    public void IgnoreListAdd_RefusesAnUnknownNameInlineAndListsAKnownOne() => UiTestHost.Run(host =>
    {
        var esi = new HttpClient(new StubEsi("""{"corporations":[{"id":98765,"name":"Test Corp"}]}"""));
        host.Replace(nameof(App.IgnoreEntryValidator), new IgnoreEntryValidator(new EsiClient(esi)));
        var menu = ShowMenu(host, host.ShowMainWindow());
        var entry = Element<TextBox>(menu, "IgnoreEntryTextBox");
        var type = Element<ComboBox>(menu, "IgnoreTypeComboBox");
        var message = Element<TextBlock>(menu, "IgnoreListMessageTextBlock");
        var list = Element<DataGrid>(menu, "IgnoreListDataGrid");
        var add = UiTestHost.LogicalDescendants(menu)
            .OfType<Button>()
            .Single(button => Equals(button.Content, UiText.MenuIgnoreListAddButton));

        entry.Text = "No Such Pilot";
        add.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        UiTestHost.WaitFor(() => message.Text.Length > 0);

        Assert.Equal(UiText.FormatEsiUnresolved("No Such Pilot", UiText.EntityTypeName(IgnoreEntryType.Pilot)), message.Text);
        Assert.Empty(list.Items);

        type.SelectedItem = type.Items.OfType<ComboBoxItem>().Single(item => Equals(item.Tag, nameof(IgnoreEntryType.Corporation)));
        entry.Text = "test corp";
        add.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        UiTestHost.WaitFor(() => list.Items.Count == 1);

        Assert.Equal(string.Empty, message.Text);
        Assert.Equal(string.Empty, entry.Text);
    });

    [Fact]
    public void IgnoreListAdd_UnexpectedLookupFailure_IsRecordedAndShownInline() =>
        IsolatedProfile.Run<WorkStream23IntegrationTests>(() => UiTestHost.Run(host =>
        {
            var esi = new HttpClient(new BrokenEsi());
            host.Replace(nameof(App.IgnoreEntryValidator), new IgnoreEntryValidator(new EsiClient(esi)));
            var menu = ShowMenu(host, host.ShowMainWindow());
            var entry = Element<TextBox>(menu, "IgnoreEntryTextBox");
            var message = Element<TextBlock>(menu, "IgnoreListMessageTextBlock");
            var add = UiTestHost.LogicalDescendants(menu)
                .OfType<Button>()
                .Single(button => Equals(button.Content, UiText.MenuIgnoreListAddButton));

            entry.Text = "Some Pilot";
            add.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            UiTestHost.WaitFor(() => message.Text.Length > 0);

            Assert.Equal(UiText.FormatEsiUnresolved("Some Pilot", UiText.EntityTypeName(IgnoreEntryType.Pilot)), message.Text);
            Assert.Empty(Element<DataGrid>(menu, "IgnoreListDataGrid").Items);
            Assert.Equal("Some Pilot", entry.Text);
            Assert.Contains("unexpected lookup fault", File.ReadAllText(EngineFailureLogPaths.GetDefaultLogPath()));
        }));

    private static void LoadRevealedStateFromTheLastBuild(UiTestHost host)
    {
        var path = Path.Combine(host.Root, "last-build-ui-state.json");
        var lastBuild = new UiStateStore(path);
        var columns = lastBuild.Current.Columns
            .Select(column => column.Id == ColumnIds.Notes ? column with { Visible = true } : column)
            .Append(new ColumnState { Id = RemovedColumnId, DisplayIndex = 4, Width = 60, Visible = true })
            .ToList();
        lastBuild.Commit(lastBuild.Current with { DeveloperTabRevealed = true, Columns = columns });
        lastBuild.SaveNow();

        Assert.Contains(RemovedColumnId, File.ReadAllText(path));

        host.Replace(nameof(App.UiState), new UiStateStore(path));
    }

    private static MenuModalWindow ShowMenu(UiTestHost host, MainWindow window)
    {
        var menu = host.Track(new MenuModalWindow(window));
        menu.WindowStartupLocation = WindowStartupLocation.Manual;
        menu.Left = -20000;
        menu.Top = -20000;
        menu.ShowActivated = false;
        menu.Show();
        UiTestHost.Pump(DispatcherPriority.Background);

        return menu;
    }

    private static InfoSheetViewModel OpenInfoSheetAndWaitForLoad(UiTestHost host, MainWindow window, PilotReportRow row)
    {
        host.Zkill.Fails = true;
        UiTestHost.Click(UiTestHost.Cell(window, row, window.ColumnPilot), MouseButton.Right, UIElement.PreviewMouseUpEvent);
        UiTestHost.Pump(DispatcherPriority.Background);
        var sheet = UiTestHost.Field<InfoSheetWindow>(window, "_infoSheet");
        Assert.NotNull(sheet);
        var viewModel = (InfoSheetViewModel)sheet!.DataContext;
        UiTestHost.WaitFor(() => viewModel.ErrorLineVisibility == Visibility.Visible);
        sheet.Close();

        return viewModel;
    }

    private static void ApplyScan(MainWindow window, params (long Id, string Name)[] pilots)
    {
        var results = pilots
            .Select(pilot => new ScanPilotResult
            {
                Pilot = new Pilot { InputName = pilot.Name, CharacterId = pilot.Id, CharacterName = pilot.Name }
            })
            .ToList();
        var scan = UiTestHost.Field<ScanPipeline>(window, "_scanPipeline")!;
        var applied = scan.ApplyRows(results, new ScanContext(1, CancellationToken.None, () => true), null);
        UiTestHost.WaitFor(() => applied.IsCompleted);
        applied.GetAwaiter().GetResult();
        window.UpdateLayout();
    }

    private static void CtrlLeftClick(MainWindow window, PilotReportRow row)
    {
        var cell = UiTestHost.Cell(window, row, window.ColumnPilot);
        UiTestHost.WithControlKeyDown(() => UiTestHost.Click(cell, MouseButton.Left, UIElement.PreviewMouseDownEvent));
    }

    private static void CtrlRightClick(MainWindow window, PilotReportRow row)
    {
        var cell = UiTestHost.Cell(window, row, window.ColumnPilot);
        UiTestHost.WithControlKeyDown(() => UiTestHost.Click(cell, MouseButton.Right, UIElement.PreviewMouseUpEvent));
    }

    private static PilotReportRow[] Shown(MainWindow window) => window.PilotGrid.Items.Cast<PilotReportRow>().ToArray();

    private static string[] ListedColumnLabels(MenuModalWindow menu) =>
        Element<ListBox>(menu, "ColumnsListBox").Items
            .Cast<object>()
            .Select(item => (string)item.GetType().GetProperty("Label")!.GetValue(item)!)
            .ToArray();

    private static T Element<T>(Window window, string name) => Assert.IsType<T>(window.FindName(name));

    private static PilotReportRow Row(long id, string name, long corporationId) => new()
    {
        CharacterId = id,
        InputName = name,
        Pilot = name,
        CorporationId = corporationId,
        Corporation = $"Corp {corporationId}",
        CorporationPlain = $"Corp {corporationId}"
    };

    private sealed class BrokenEsi : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new ApplicationException("unexpected lookup fault");
    }

    private sealed class StubEsi(string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) });
    }
}
