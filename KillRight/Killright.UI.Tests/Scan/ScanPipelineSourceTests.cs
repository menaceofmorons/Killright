using Xunit;

namespace Killright.UI.Tests.Scan;

public sealed class ScanPipelineSourceTests
{
    [Fact]
    public void StallMonitorStart_IsTimed()
    {
        var source = ReadMainWindow();

        Assert.Matches(@"timings\.Measure\(ScanTimings\.ScanLevel, ""stall_monitor_start""\)\)\s*\{\s*stallMonitor = await Dispatcher\.InvokeAsync\(\(\) => UiStallMonitor\.Start\(Dispatcher\)\);\s*\}", source);
    }

    [Fact]
    public void GridUpdate_OnlyInApplyRowsAndOnlyForTheCurrentScan()
    {
        var source = ReadMainWindow();
        var applyStart = source.IndexOf("private async Task ApplyRowsAsync(", StringComparison.Ordinal);
        var core = source[..applyStart];
        var apply = source[applyStart..];

        Assert.DoesNotContain("_viewModel.Pilots.Clear()", core);
        Assert.DoesNotContain("_viewModel.Pilots.Add(", core);
        Assert.DoesNotContain("_viewModel.Pilots.ReplaceAll(", core);
        Assert.Contains("Dispatcher.InvokeAsync(() =>", apply);
        Assert.Contains("if (!context.IsCurrent())", apply);
        Assert.Contains("_viewModel.Pilots.ReplaceAll(rows)", apply);
        Assert.DoesNotContain("_viewModel.Pilots.Clear()", apply);
        Assert.DoesNotContain("_viewModel.Pilots.Add(", apply);
    }

    [Fact]
    public void GridUpdate_RecordsSubPhasesAndLayoutBeforeRender()
    {
        var source = ReadMainWindow();
        var apply = source[source.IndexOf("private async Task ApplyRowsAsync(", StringComparison.Ordinal)..];

        foreach (var phase in new[] { "grid_update", "grid_filters_clear", "grid_flag", "grid_replace", "grid_layout", "grid_render" })
            Assert.Contains($"\"{phase}\"", apply);

        Assert.True(apply.IndexOf("\"grid_update\"", StringComparison.Ordinal) < apply.IndexOf("\"grid_layout\"", StringComparison.Ordinal));
        Assert.True(apply.IndexOf("\"grid_layout\"", StringComparison.Ordinal) < apply.IndexOf("\"grid_render\"", StringComparison.Ordinal));
        Assert.Matches(@"""grid_layout""\)\)\s*\{\s*await Dispatcher\.InvokeAsync\(\(\) => \{ \}, DispatcherPriority\.Loaded\);", apply);
        Assert.Matches(@"""grid_render""\)\)\s*\{\s*await Dispatcher\.InvokeAsync\(\(\) => \{ \}, DispatcherPriority\.ContextIdle\);", apply);
    }

    [Fact]
    public void ClipboardChanged_HandsTheListToTheCoordinatorAndIsNotAsync()
    {
        var source = ReadMainWindow();

        Assert.DoesNotContain("async void ClipboardChanged", source);
        Assert.Contains("_scanCoordinator.Submit(pilotNames, timings)", source);
        Assert.Contains("App.PurgeScheduler.ScanStarted", source);
        Assert.Contains("App.PurgeScheduler.ScanFinished()", source);
    }

    [Fact]
    public void GridFilters_AreClearedByCtrlRAndHidingAFilteredColumn()
    {
        var source = ReadMainWindow();

        Assert.Contains("e.Key == Key.R", source);
        Assert.Contains("if (_filters.CarriesFilter(columnId))", source);
        Assert.Contains("_columnsById[columnId].Visibility != Visibility.Visible", source);
    }

    private static string ReadMainWindow()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "KillRight.sln")))
            directory = directory.Parent;

        Assert.NotNull(directory);

        return File.ReadAllText(Path.Combine(directory!.FullName, "Killright.UI", "MainWindow.xaml.cs")).Replace("\r\n", "\n");
    }
}
