using System.Globalization;
using System.IO;
using Killright.UI.Configuration;
using Xunit;

namespace Killright.UI.Tests.Configuration;

public sealed class SettingsLimitsTests
{
    [Theory]
    [InlineData("style", "generalVictimKillLossRatio", -1, 0)]
    [InlineData("style", "generalVictimSoloLossRatio", -1, 0)]
    [InlineData("style", "generalSoloRatioPercent", -1, 0)]
    [InlineData("style", "generalSoloRatioPercent", 101, 100)]
    [InlineData("style", "soloBeginnerSoloKills", 0, 1)]
    [InlineData("style", "gangBeginnerShipKills", -5, 1)]
    [InlineData("recentRefresh", "skipWindowHours", 0, 1)]
    [InlineData("recentRefresh", "skipWindowHours", 169, 168)]
    [InlineData("purge", "minimumIntervalHours", 0, 1)]
    [InlineData("purge", "minimumIntervalHours", 2147483647, 168)]
    public void Load_ValueOutsideLimits_UsesTheNearestLimitAndLogsIt(string section, string key, int read, int used)
    {
        var log = new List<string>();

        var settings = Load($$"""{ "{{section}}": { "{{key}}": {{read}} } }""", log);

        Assert.Equal(used, Value(settings, $"{section}.{key}"));
        var line = Assert.Single(log, entry => entry.Contains($"'{section}.{key}'"));
        Assert.Contains($"read as {read}; using {used} ", line);
    }

    [Theory]
    [InlineData("style.generalVictimKillLossRatio", 0.2)]
    [InlineData("style.generalVictimSoloLossRatio", 0.7)]
    [InlineData("style.generalSoloRatioPercent", 60)]
    [InlineData("style.soloBeginnerSoloKills", 25)]
    [InlineData("style.gangBeginnerShipKills", 50)]
    [InlineData("recentRefresh.skipWindowHours", 1)]
    [InlineData("purge.minimumIntervalHours", 4)]
    public void Load_MissingKey_TakesTheDefaultAndLogsIt(string name, double expected)
    {
        var log = new List<string>();

        var settings = Load("{}", log);

        Assert.Equal(expected, Value(settings, name));
        var line = Assert.Single(log, entry => entry.Contains($"'{name}'"));
        Assert.Contains(string.Create(CultureInfo.CurrentCulture, $"using the default {expected}."), line);
    }

    [Fact]
    public void Load_ShippedSettingsFile_HoldsTheSevenValues()
    {
        var result = ApplicationSettingsLoader.Load();

        Assert.True(result.Succeeded, result.Failure);
        var settings = result.Settings!;
        Assert.Equal(0.2, settings.Style.GeneralVictimKillLossRatio);
        Assert.Equal(0.7, settings.Style.GeneralVictimSoloLossRatio);
        Assert.Equal(60, settings.Style.GeneralSoloRatioPercent);
        Assert.Equal(25, settings.Style.SoloBeginnerSoloKills);
        Assert.Equal(50, settings.Style.GangBeginnerShipKills);
        Assert.Equal(TimeSpan.FromHours(1), settings.RecentRefresh.SkipWindow);
        Assert.Equal(TimeSpan.FromHours(4), settings.Purge.MinimumInterval);
    }

    private static double Value(ApplicationSettings settings, string name) => name switch
    {
        "style.generalVictimKillLossRatio" => settings.Style.GeneralVictimKillLossRatio,
        "style.generalVictimSoloLossRatio" => settings.Style.GeneralVictimSoloLossRatio,
        "style.generalSoloRatioPercent" => settings.Style.GeneralSoloRatioPercent,
        "style.soloBeginnerSoloKills" => settings.Style.SoloBeginnerSoloKills,
        "style.gangBeginnerShipKills" => settings.Style.GangBeginnerShipKills,
        "recentRefresh.skipWindowHours" => settings.RecentRefresh.SkipWindowHours,
        "purge.minimumIntervalHours" => settings.Purge.MinimumIntervalHours,
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, null)
    };

    private static ApplicationSettings Load(string json, List<string> log)
    {
        var path = Path.Combine(Path.GetTempPath(), $"killright-settings-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, json);

        try
        {
            var result = ApplicationSettingsLoader.Load(path, log.Add);

            Assert.True(result.Succeeded, result.Failure);
            return result.Settings!;
        }
        finally
        {
            File.Delete(path);
        }
    }
}
