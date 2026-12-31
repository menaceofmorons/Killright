using System.Windows;
using System.Windows.Input;
using Killright.Shared.Diagnostics;
using Killright.UI.InfoSheet;
using Killright.UI.ViewModels;
using Xunit;

namespace Killright.UI.Tests.InfoSheet;

[Collection(SharedApplicationResourcesCollection.Name)]
public sealed class InfoSheetLoadTimingTests
{
    [Fact]
    public void SheetLoad_WritesAPopupLoadRowWithTheLookupTag_AndTheZkillRequestCounter() =>
        IsolatedProfile.Run<InfoSheetLoadTimingTests>(() => UiTestHost.Run(
            host =>
            {
                var looked = new PilotReportRow { CharacterId = 2116955190, InputName = "Alpha", Pilot = "Alpha" };
                var unreachable = new PilotReportRow { CharacterId = 95465499, InputName = "Bravo", Pilot = "Bravo" };
                var window = host.ShowMainWindow(looked, unreachable);

                AssertLoad(OpenAndReadTimings(window, looked), looked, "live", requests: "1");
                AssertLoad(OpenAndReadTimings(window, looked), looked, "cache", requests: "0");

                host.Zkill.Fails = true;

                AssertLoad(OpenAndReadTimings(window, unreachable), unreachable, "failed", requests: "1");
            },
            developer: true,
            timing: true));

    private static void AssertLoad(IReadOnlyList<string[]> rows, PilotReportRow pilot, string tag, string requests)
    {
        var load = Assert.Single(rows, row => row[5] == "popup_load");
        var counter = Assert.Single(rows, row => row[5] == "count_zkill_requests");

        Assert.Equal(pilot.CharacterId.ToString(), load[4]);
        Assert.Equal(tag, load[7]);
        Assert.Equal(requests, counter[6]);
    }

    private static IReadOnlyList<string[]> OpenAndReadTimings(MainWindow window, PilotReportRow row)
    {
        var path = ScanTimingLogPaths.GetDefaultLogPath();
        File.Delete(path);

        UiTestHost.Click(UiTestHost.Cell(window, row, window.ColumnPilot), MouseButton.Right, UIElement.PreviewMouseUpEvent);
        UiTestHost.WaitFor(() => File.Exists(path) && File.ReadAllText(path).Contains("count_zkill_requests", StringComparison.Ordinal));
        UiTestHost.Field<InfoSheetWindow>(window, "_infoSheet")?.Close();

        return File.ReadAllLines(path).Skip(1).Select(line => line.Split(',')).ToArray();
    }
}
