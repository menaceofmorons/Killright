using Killright.Core.Style;
using Killright.UI.Style;
using Killright.UI.ViewModels;
using Xunit;

namespace Killright.UI.Tests.ViewModels;

public sealed class PilotGridHeaderAndTooltipTests
{
    [Theory]
    [InlineData(StyleClassification.Solo, StyleClassification.Gang)]
    [InlineData(StyleClassification.Blob, StyleClassification.Inactive)]
    [InlineData(StyleClassification.Unknown, StyleClassification.Victim)]
    public void StyleTooltip_ShowsGeneralAndRecentWords(StyleClassification general, StyleClassification recent)
    {
        var row = new PilotReportRow
        {
            GeneralStyle = StyleDisplayFormatter.Format(general),
            RecentStyle = StyleDisplayFormatter.Format(recent)
        };

        Assert.Equal($"{StyleDisplayFormatter.Format(general)} / {StyleDisplayFormatter.Format(recent)}", row.StyleTooltip);
    }

    [Fact]
    public void StyleTooltip_BlankCell_IsNull()
    {
        Assert.Null(new PilotReportRow().StyleTooltip);
    }

    [Theory]
    [InlineData(500001L, "Caldari State")]
    [InlineData(500004L, "Gallente Federation")]
    [InlineData(500002L, "Minmatar Republic")]
    [InlineData(500003L, "Amarr Empire")]
    [InlineData(500011L, "Angel Cartel")]
    [InlineData(500010L, "Guristas Pirates")]
    public void FactionTooltip_GivesFullName(long factionId, string name)
    {
        Assert.Equal(name, PilotGridTooltips.FactionName(factionId, _ => name));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(123L)]
    public void FactionTooltip_BlankCell_IsNull(long? factionId)
    {
        Assert.Null(PilotGridTooltips.FactionName(factionId, _ => "Name"));
    }

    [Fact]
    public void FactionTooltip_NameNotFound_IsNull()
    {
        Assert.Null(PilotGridTooltips.FactionName(500001, _ => null));
    }
}
