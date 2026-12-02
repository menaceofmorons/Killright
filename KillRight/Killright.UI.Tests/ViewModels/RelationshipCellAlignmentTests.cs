using System.Windows;
using Killright.UI.Resources;
using Killright.UI.ViewModels;
using Xunit;

namespace Killright.UI.Tests.ViewModels;

public sealed class RelationshipCellAlignmentTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void EmptyValueHasNoGlyphAndNoOffset(string? band)
    {
        Assert.Equal(Visibility.Collapsed, RelationshipCellAlignment.GlyphVisibility(band));
        Assert.Equal(new Thickness(0), RelationshipCellAlignment.StrengthMargin(band));
    }

    [Theory]
    [InlineData("1")]
    [InlineData("2")]
    [InlineData("3")]
    public void ValueWithGlyphKeepsGlyphAndGap(string band)
    {
        Assert.Equal(Visibility.Visible, RelationshipCellAlignment.GlyphVisibility(band));
        Assert.Equal(new Thickness(0, 0, 4, 0), RelationshipCellAlignment.StrengthMargin(band));
    }

    [Fact]
    public void RowDefaultsToCentredDash()
    {
        var row = new PilotReportRow();

        Assert.Equal(UiText.PlaceholderDash, row.RelationshipStrengthDisplay);
        Assert.Equal(Visibility.Collapsed, row.RelationshipGlyphVisibility);
        Assert.Equal(new Thickness(0), row.RelationshipStrengthMargin);
    }

    [Fact]
    public void RowLayoutFollowsConfidenceBand()
    {
        var row = new PilotReportRow();
        var changed = new List<string?>();
        row.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        row.RelationshipConfidenceBand = "3";

        Assert.Equal(Visibility.Visible, row.RelationshipGlyphVisibility);
        Assert.Equal(new Thickness(0, 0, 4, 0), row.RelationshipStrengthMargin);
        Assert.Contains(nameof(PilotReportRow.RelationshipGlyphVisibility), changed);
        Assert.Contains(nameof(PilotReportRow.RelationshipStrengthMargin), changed);

        row.RelationshipConfidenceBand = null;

        Assert.Equal(Visibility.Collapsed, row.RelationshipGlyphVisibility);
    }
}
