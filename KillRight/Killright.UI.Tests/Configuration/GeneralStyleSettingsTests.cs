using System.IO;
using Killright.Core.Style;
using Killright.Shared.zKill;
using Killright.UI.Configuration;
using Xunit;

namespace Killright.UI.Tests.Configuration;

[CollectionDefinition("GeneralStyle", DisableParallelization = true)]
public sealed class GeneralStyleCollection;

[Collection("GeneralStyle")]
public sealed class GeneralStyleSettingsTests : IDisposable
{
    public void Dispose() => new StyleSettings().ConfigureGeneralStyle();

    [Theory]
    [InlineData(2, 10, 0, 0, 2, StyleClassification.Victim)]
    [InlineData(21, 100, 0, 0, 15, StyleClassification.GangBeginner)]
    [InlineData(10, 50, 0, 0, 7, StyleClassification.Victim)]
    [InlineData(10, 50, 0, 0, 6, StyleClassification.GangBeginner)]
    [InlineData(100, 10, 60, 25, 0, StyleClassification.Solo)]
    [InlineData(100, 10, 60, 24, 0, StyleClassification.SoloBeginner)]
    [InlineData(100, 10, 59.9, 24, 0, StyleClassification.Gang)]
    [InlineData(50, 10, 10, 2, 0, StyleClassification.Gang)]
    [InlineData(49, 10, 10, 2, 0, StyleClassification.GangBeginner)]
    public void Classify_ShippedSettings_GivesTheSameResultAsBefore(
        int shipKills,
        int shipLosses,
        double soloRatio,
        int soloKills,
        int soloLosses,
        StyleClassification expected)
    {
        LoadShipped().Style.ConfigureGeneralStyle();

        Assert.Equal(expected, Classify(shipKills, shipLosses, soloRatio, soloKills, soloLosses));
    }

    [Theory]
    [InlineData("generalVictimKillLossRatio", "0.3", 25, 100, 0, 0, 20, StyleClassification.Victim)]
    [InlineData("generalVictimSoloLossRatio", "0.5", 10, 50, 0, 0, 6, StyleClassification.Victim)]
    [InlineData("generalSoloRatioPercent", "50", 100, 10, 55, 30, 0, StyleClassification.Solo)]
    [InlineData("soloBeginnerSoloKills", "10", 100, 10, 70, 15, 0, StyleClassification.Solo)]
    [InlineData("gangBeginnerShipKills", "20", 30, 10, 10, 2, 0, StyleClassification.Gang)]
    public void Classify_ChangedSetting_MovesTheBoundary(
        string key,
        string value,
        int shipKills,
        int shipLosses,
        double soloRatio,
        int soloKills,
        int soloLosses,
        StyleClassification expected)
    {
        new StyleSettings().ConfigureGeneralStyle();
        var before = Classify(shipKills, shipLosses, soloRatio, soloKills, soloLosses);

        Load($$"""{ "style": { "{{key}}": {{value}} } }""").Style.ConfigureGeneralStyle();
        var after = Classify(shipKills, shipLosses, soloRatio, soloKills, soloLosses);

        Assert.NotEqual(expected, before);
        Assert.Equal(expected, after);
    }

    private static StyleClassification Classify(int shipKills, int shipLosses, double soloRatio, int soloKills, int soloLosses)
    {
        return GeneralStyleClassifier.Classify(new zKillStatistics
        {
            shipsDestroyed = shipKills,
            shipsLost = shipLosses,
            soloRatio = soloRatio,
            soloKills = soloKills,
            soloLosses = soloLosses,
            avgGangSize = 2
        }).Classification;
    }

    private static ApplicationSettings LoadShipped()
    {
        var result = ApplicationSettingsLoader.Load();

        Assert.True(result.Succeeded, result.Failure);
        return result.Settings!;
    }

    private static ApplicationSettings Load(string json)
    {
        var path = Path.Combine(Path.GetTempPath(), $"killright-settings-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, json);

        try
        {
            var result = ApplicationSettingsLoader.Load(path);

            Assert.True(result.Succeeded, result.Failure);
            return result.Settings!;
        }
        finally
        {
            File.Delete(path);
        }
    }
}
