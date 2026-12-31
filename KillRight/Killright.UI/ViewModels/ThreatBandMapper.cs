using Killright.UI.Configuration;

namespace Killright.UI.ViewModels;

public static class ThreatBandMapper
{
    public const string None = "None";
    public const string Unknown = "Unk";

    public static string PositionKey(int position) => position.ToString(System.Globalization.CultureInfo.InvariantCulture);

    public static string MapScore(int? score, IReadOnlyList<ThreatBandSetting> bands)
    {
        if (score is not int value)
            return Unknown;

        if (value <= 0)
            return None;

        for (var index = 0; index < bands.Count; index++)
        {
            if (value >= bands[index].MinimumScore && value <= bands[index].MaximumScore)
                return PositionKey(index + 1);
        }

        return None;
    }
}
