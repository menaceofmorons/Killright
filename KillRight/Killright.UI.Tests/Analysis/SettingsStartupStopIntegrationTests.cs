using Xunit;

namespace Killright.UI.Tests.Analysis;

public sealed class SettingsStartupStopIntegrationTests
{
    [Fact]
    public void BuiltApplication_WithTheSettingsFileRemoved_ShowsTheDialogLogsAndExitsOnOk()
    {
        var logged = BuiltApplicationStartup.Run(appFolder => File.Delete(Path.Combine(appFolder, "config", "settings.json"))).Logged;

        Assert.Contains("Startup refused", logged);
        Assert.Contains("not found", logged);
    }

    [Fact]
    public void BuiltApplication_WithRetryCountBelowOne_LogsTheKeyAndExitsWithoutOpeningAWindow()
    {
        var logged = BuiltApplicationStartup.Run(appFolder =>
        {
            var invalid = IntegrationPaths.WriteSettingsWithRetryCount(0);
            File.Move(invalid, Path.Combine(appFolder, "config", "settings.json"), overwrite: true);
        }).Logged;

        Assert.Contains("Startup refused", logged);
        Assert.Contains("network.zkill.retryCount", logged);
    }
}
