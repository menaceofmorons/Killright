using System.Text.Json.Nodes;
using Killright.UI.Configuration;
using Xunit;

namespace Killright.UI.Tests.Analysis;

[Collection("RealEngine")]
public sealed class EngineSettingsStartupTests
{
    [Theory]
    [InlineData("recentVictimKillLossRatio", null)]
    [InlineData("recentVictimKillLossRatio", -0.1)]
    [InlineData("recentVictimSoloLossRatio", null)]
    [InlineData("recentVictimSoloLossRatio", 1.1)]
    public void BuiltApplication_WithABadEngineSetting_ShowsTheEngineSettingsDialogLogsTheKeyAndExits(string key, double? value)
    {
        using var profile = new TemporaryUserProfile();

        var run = BuiltApplicationStartup.Run(
            appFolder => ChangeStyleValue(Path.Combine(appFolder, "config", "settings.json"), key, value),
            profile.Path);

        Assert.Equal(StartupFailureMessage.TextFor(StartupFailureReason.EngineSettingsRejected), run.DialogText);
        Assert.Contains("settings_failure", run.Logged);
        Assert.Contains(key, run.Logged);
    }

    private static void ChangeStyleValue(string settingsPath, string key, double? value)
    {
        var root = JsonNode.Parse(File.ReadAllText(settingsPath))!;
        var style = root["style"]!.AsObject();

        Assert.True(style.ContainsKey(key), $"The shipped settings file has no style.{key}.");

        if (value is { } replacement)
            style[key] = replacement;
        else
            style.Remove(key);

        File.WriteAllText(settingsPath, root.ToJsonString());
    }
}
