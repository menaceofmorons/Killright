using Xunit;

namespace Killright.UI.Tests.Analysis;

public sealed class SettingsStartupStopIntegrationTests
{
    [Fact]
    public void BuiltApplication_WithTheSettingsFileRemoved_ShowsTheDialogLogsAndExitsOnOk()
    {
        using var profile = new TemporaryUserProfile();

        var logged = BuiltApplicationStartup.Run(
            appFolder => File.Delete(Path.Combine(appFolder, "config", "settings.json")),
            profile.Path).Logged;

        Assert.Contains("Startup refused", logged);
        Assert.Contains("not found", logged);
    }

    [Fact]
    public void BuiltApplication_WithRetryCountBelowOne_LogsTheKeyAndExitsWithoutOpeningAWindow()
    {
        using var profile = new TemporaryUserProfile();

        var logged = BuiltApplicationStartup.Run(appFolder =>
        {
            var invalid = IntegrationPaths.WriteSettingsWithRetryCount(0);
            File.Move(invalid, Path.Combine(appFolder, "config", "settings.json"), overwrite: true);
        }, profile.Path).Logged;

        Assert.Contains("Startup refused", logged);
        Assert.Contains("network.zkill.retryCount", logged);
    }
}
