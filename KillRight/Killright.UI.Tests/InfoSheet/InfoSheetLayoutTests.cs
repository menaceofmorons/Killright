using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using Killright.Core.InfoSheet;
using Killright.UI.InfoSheet;
using Killright.UI.Resources;
using Killright.UI.ViewModels;
using Xunit;

namespace Killright.UI.Tests.InfoSheet;

[Collection(SharedApplicationResourcesCollection.Name)]
public sealed class InfoSheetLayoutTests
{
    [Fact]
    public void Sheet_PlacesBirthdayThenThreatAndSecThenGeneralAndRecentThenTheTable() => UiTestHost.Run(host =>
    {
        var content = Lay(host, factionId: null);

        var birthday = Position(content, UiText.InfoSheetLabelBirthday);
        var threat = Position(content, UiText.InfoSheetLabelThreat);
        var sec = Position(content, UiText.InfoSheetLabelSec);
        var general = Position(content, UiText.InfoSheetLabelGeneral);
        var recent = Position(content, UiText.InfoSheetLabelRecent);
        var kills = Position(content, UiText.InfoSheetTableKills);

        Assert.True(birthday.Y < threat.Y);
        Assert.Equal(threat.Y, sec.Y);
        Assert.True(threat.X < sec.X);
        Assert.True(sec.Y < general.Y);
        Assert.Equal(general.Y, recent.Y);
        Assert.True(general.X < recent.X);
        Assert.True(recent.Y < kills.Y);
    });

    [Fact]
    public void Table_ShowsTheWeekAndTotalValuesUnderKillsSolosAndLosses() => UiTestHost.Run(host =>
    {
        var content = Lay(host, factionId: null);
        var viewModel = (InfoSheetViewModel)((FrameworkElement)content.Parent).DataContext;
        var table = (Grid)Texts(content).Single(text => text.Text == UiText.InfoSheetTableKills).Parent;

        string Cell(int row, int column) => table.Children.OfType<TextBlock>()
            .Single(text => Grid.GetRow(text) == row && Grid.GetColumn(text) == column).Text;

        Assert.Equal(
            new[] { UiText.InfoSheetTableKills, UiText.InfoSheetTableSolos, UiText.InfoSheetTableLosses },
            new[] { Cell(0, 1), Cell(0, 2), Cell(0, 3) });
        Assert.Equal(UiText.InfoSheetTableWeek, Cell(1, 0));
        Assert.Equal(
            new[] { viewModel.WeekKillsValue, viewModel.WeekSolosValue, viewModel.WeekLossesValue },
            new[] { Cell(1, 1), Cell(1, 2), Cell(1, 3) });
        Assert.Equal(UiText.InfoSheetTableTotal, Cell(2, 0));
        Assert.Equal(new[] { "41", "7", "12" }, new[] { Cell(2, 1), Cell(2, 2), Cell(2, 3) });
    });

    [Fact]
    public void FactionLine_FollowsTheTableAndShowsTheFactionName() => UiTestHost.Run(host =>
    {
        var content = Lay(host, factionId: 500004);
        var line = Line(content, UiText.InfoSheetLabelFaction);

        Assert.Equal(Visibility.Visible, line.Visibility);
        Assert.Equal("Gallente Federation", line.Inlines.OfType<Run>().Last().Text);
        Assert.True(Position(content, UiText.InfoSheetTableTotal).Y < Position(content, UiText.InfoSheetLabelFaction).Y);
    });

    [Fact]
    public void FactionLine_PilotNotEnlisted_IsCollapsed() => UiTestHost.Run(host =>
    {
        var content = Lay(host, factionId: null);

        Assert.Equal(Visibility.Collapsed, Line(content, UiText.InfoSheetLabelFaction).Visibility);
    });

    private static FrameworkElement Lay(UiTestHost host, long? factionId)
    {
        var row = new PilotReportRow { CharacterId = 1, InputName = "Alpha", Pilot = "Alpha", FactionId = factionId };
        var viewModel = new InfoSheetViewModel(
            row,
            false,
            _ => Task.FromResult<InfoSheetTotals?>(new InfoSheetTotals(41, 7, 12)),
            _ => Task.FromResult<DateOnly?>(new DateOnly(2019, 4, 7)),
            _ => Task.FromResult<PilotLastActivitySummary?>(null),
            _ => "Gallente Federation");
        var sheet = host.Track(new InfoSheetWindow(viewModel));
        var content = (FrameworkElement)sheet.Content;

        viewModel.LoadAsync().GetAwaiter().GetResult();
        UiTestHost.Pump();
        content.Measure(new Size(600, 900));
        content.Arrange(new Rect(content.DesiredSize));
        content.UpdateLayout();

        return content;
    }

    private static IEnumerable<TextBlock> Texts(DependencyObject root) =>
        UiTestHost.LogicalDescendants(root).OfType<TextBlock>();

    private static TextBlock Line(DependencyObject root, string label) =>
        Texts(root).Single(text => text.Inlines.OfType<Run>().Any(run => run.Text == label) || text.Text == label);

    private static Point Position(FrameworkElement root, string label) =>
        Line(root, label).TransformToAncestor(root).Transform(new Point(0, 0));
}
