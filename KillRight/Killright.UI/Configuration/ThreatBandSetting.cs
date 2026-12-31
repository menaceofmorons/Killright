namespace Killright.UI.Configuration;

public sealed class ThreatBandSetting
{
    public int MinimumScore { get; init; }

    public int MaximumScore { get; init; }

    public static IReadOnlyList<ThreatBandSetting> Defaults { get; } = new[]
    {
        new ThreatBandSetting { MinimumScore = 1, MaximumScore = 20 },
        new ThreatBandSetting { MinimumScore = 21, MaximumScore = 40 },
        new ThreatBandSetting { MinimumScore = 41, MaximumScore = 60 },
        new ThreatBandSetting { MinimumScore = 61, MaximumScore = 80 },
        new ThreatBandSetting { MinimumScore = 81, MaximumScore = 100 }
    };

    public static IReadOnlyList<ThreatBandSetting> ValidateOrDefault(IReadOnlyList<ThreatBandSetting>? bands)
    {
        return FirstProblem(bands) is null
            ? bands!.OrderBy(band => band.MinimumScore).ToList()
            : Defaults;
    }

    public static string? FirstProblem(IReadOnlyList<ThreatBandSetting>? bands)
    {
        if (bands is null)
            return "null";

        if (bands.Count == 0)
            return "empty";

        var expectedMinimum = 1;

        foreach (var band in bands.OrderBy(band => band.MinimumScore))
        {
            if (band.MinimumScore != expectedMinimum || band.MaximumScore < band.MinimumScore)
                return "gapped, overlapping or not starting at 1";

            expectedMinimum = band.MaximumScore + 1;
        }

        return expectedMinimum == 101 ? null : "not covering 1 to 100";
    }
}
