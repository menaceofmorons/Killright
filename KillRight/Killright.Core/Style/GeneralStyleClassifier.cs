//using Killright.Integration.zKill;
using Killright.Shared.zKill;

namespace Killright.Core.Style;

public static class GeneralStyleClassifier
{
    private static double _blobMinimumAverageAttackers = 5;
    private static double _fleetMinimumAverageAttackers = 11;
    private static double _podderMinimumSharePercent = 35;
    private static int _podderMinimumKillCount = 5;
    private static double _victimKillLossRatio = GeneralStyleDefaults.VictimKillLossRatio;
    private static double _victimSoloLossRatio = GeneralStyleDefaults.VictimSoloLossRatio;
    private static double _soloRatioPercent = GeneralStyleDefaults.SoloRatioPercent;
    private static int _soloBeginnerSoloKills = GeneralStyleDefaults.SoloBeginnerSoloKills;
    private static int _gangBeginnerShipKills = GeneralStyleDefaults.GangBeginnerShipKills;

    public static void Configure(
        double blobMinimumAverageAttackers,
        double fleetMinimumAverageAttackers,
        double podderMinimumSharePercent,
        int podderMinimumKillCount,
        double victimKillLossRatio = GeneralStyleDefaults.VictimKillLossRatio,
        double victimSoloLossRatio = GeneralStyleDefaults.VictimSoloLossRatio,
        double soloRatioPercent = GeneralStyleDefaults.SoloRatioPercent,
        int soloBeginnerSoloKills = GeneralStyleDefaults.SoloBeginnerSoloKills,
        int gangBeginnerShipKills = GeneralStyleDefaults.GangBeginnerShipKills)
    {
        _blobMinimumAverageAttackers = blobMinimumAverageAttackers;
        _fleetMinimumAverageAttackers = fleetMinimumAverageAttackers;
        _podderMinimumSharePercent = podderMinimumSharePercent;
        _podderMinimumKillCount = podderMinimumKillCount;
        _victimKillLossRatio = victimKillLossRatio;
        _victimSoloLossRatio = victimSoloLossRatio;
        _soloRatioPercent = soloRatioPercent;
        _soloBeginnerSoloKills = soloBeginnerSoloKills;
        _gangBeginnerShipKills = gangBeginnerShipKills;
    }

    public static GeneralStyleResult Classify(zKillStatistics? statistics)
    {
        if (statistics is null)
            return new GeneralStyleResult(StyleClassification.Unknown, false);

        var shipsDestroyed = Math.Max(0, statistics.shipsDestroyed - statistics.podKills);
        var shipsLost = Math.Max(0, statistics.shipsLost - statistics.podLosses);

        if (shipsDestroyed == 0 && shipsLost > 0)
            return new GeneralStyleResult(StyleClassification.Victim, false);

        if (statistics.NoHistory || shipsDestroyed == 0)
            return new GeneralStyleResult(StyleClassification.Inactive, false);

        if (shipsLost > 0)
        {
            var destroyedToLostRatio = shipsDestroyed / (double)shipsLost;
            var soloLossesToDestroyedRatio = statistics.soloLosses / (double)shipsDestroyed;

            if (destroyedToLostRatio <= _victimKillLossRatio && soloLossesToDestroyedRatio >= _victimSoloLossRatio)
                return new GeneralStyleResult(StyleClassification.Victim, false);
        }

        StyleClassification classification;

        if (statistics.soloRatio >= _soloRatioPercent)
        {
            classification = statistics.soloKills < _soloBeginnerSoloKills
                ? StyleClassification.SoloBeginner
                : StyleClassification.Solo;
        }
        else if (statistics.avgGangSize < _blobMinimumAverageAttackers)
        {
            classification = shipsDestroyed < _gangBeginnerShipKills
                ? StyleClassification.GangBeginner
                : StyleClassification.Gang;
        }
        else if (statistics.avgGangSize < _fleetMinimumAverageAttackers)
        {
            classification = StyleClassification.Blob;
        }
        else
        {
            classification = StyleClassification.Fleet;
        }

        var isPodder = IsPodder(classification, statistics.podKills, shipsDestroyed);

        return new GeneralStyleResult(classification, isPodder);
    }

    private static bool IsPodder(StyleClassification classification, int podKills, int shipsDestroyedExcludingPods)
    {
        if (classification is not (StyleClassification.Solo or StyleClassification.SoloBeginner
            or StyleClassification.Gang or StyleClassification.GangBeginner or StyleClassification.Blob))
        {
            return false;
        }

        if (shipsDestroyedExcludingPods == 0 || podKills < _podderMinimumKillCount)
            return false;

        var sharePercent = podKills / (double)shipsDestroyedExcludingPods * 100;

        return sharePercent >= _podderMinimumSharePercent;
    }
}
