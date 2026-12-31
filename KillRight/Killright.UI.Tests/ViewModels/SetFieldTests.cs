using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using Killright.Core.InfoSheet;
using Killright.UI.InfoSheet;
using Killright.UI.ViewModels;
using Xunit;

namespace Killright.UI.Tests.ViewModels;

public sealed class SetFieldTests
{
    [Fact]
    public void SetField_ChangedValue_AssignsAndRaisesOnce()
    {
        var raised = new List<string?>();
        PropertyChangedEventHandler handler = (_, e) => raised.Add(e.PropertyName);
        var field = 1;

        var changed = PropertyChangeNotifier.SetField(this, handler, ref field, 2, "Value");

        Assert.True(changed);
        Assert.Equal(2, field);
        Assert.Equal(["Value"], raised);
    }

    [Fact]
    public void SetField_SameValue_DoesNotRaise()
    {
        var raised = 0;
        PropertyChangedEventHandler handler = (_, _) => raised++;
        var field = 1;

        var changed = PropertyChangeNotifier.SetField(this, handler, ref field, 1, "Value");

        Assert.False(changed);
        Assert.Equal(0, raised);
    }

    [Fact]
    public void PilotReportRow_FlagChanged_RaisesPropertyAndRowBackgroundOnce()
    {
        var row = new PilotReportRow();
        var raised = Record(row);

        row.IsNewPilot = true;
        row.IsNewPilot = true;

        Assert.Equal([nameof(PilotReportRow.IsNewPilot), nameof(PilotReportRow.RowBackgroundKind)], raised);
    }

    [Fact]
    public void PilotReportRow_SameHighlightBrush_RaisesOnlyRowBackground()
    {
        var row = new PilotReportRow { HighlightBrush = Brushes.Red };
        var raised = Record(row);

        row.HighlightBrush = Brushes.Red;

        Assert.Equal([nameof(PilotReportRow.RowBackgroundKind)], raised);
    }

    [Fact]
    public void PilotReportRow_ChangedHighlightBrush_RaisesBrushHasHighlightAndRowBackground()
    {
        var row = new PilotReportRow();
        var raised = Record(row);

        row.HighlightBrush = Brushes.Red;

        Assert.Equal(
            [nameof(PilotReportRow.HighlightBrush), nameof(PilotReportRow.HasHighlight), nameof(PilotReportRow.RowBackgroundKind)],
            raised);
    }

    [Fact]
    public async Task InfoSheetViewModel_Load_RaisesChangedValuesOnceAndSkipsEqualOnes()
    {
        var viewModel = new InfoSheetViewModel(
            new PilotReportRow(),
            developerModeRevealed: false,
            _ => Task.FromResult<InfoSheetTotals?>(null),
            _ => Task.FromResult<DateOnly?>(null),
            _ => Task.FromResult<PilotLastActivitySummary?>(null));
        var raised = Record(viewModel);

        await viewModel.LoadAsync();

        Assert.Single(raised, nameof(InfoSheetViewModel.BirthdayValue));
        Assert.Single(raised, nameof(InfoSheetViewModel.LastActivityBodyVisibility));
        Assert.Equal(Visibility.Collapsed, viewModel.LastActivityKillOnlyVisibility);
        Assert.DoesNotContain(nameof(InfoSheetViewModel.LastActivityKillOnlyVisibility), raised);
    }

    private static List<string?> Record(INotifyPropertyChanged source)
    {
        var raised = new List<string?>();
        source.PropertyChanged += (_, e) => raised.Add(e.PropertyName);
        return raised;
    }
}
