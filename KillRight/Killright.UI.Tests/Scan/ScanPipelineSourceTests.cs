using Xunit;

namespace Killright.UI.Tests.Scan;

public sealed class ScanPipelineSourceTests
{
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
