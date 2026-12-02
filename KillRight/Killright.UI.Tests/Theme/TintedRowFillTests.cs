using System.Windows;
using System.Windows.Media;
using Killright.UI.Analysis;
using Killright.UI.Configuration;
using Killright.UI.Theme;
using Killright.UI.UiState;
using Killright.UI.ViewModels;
using Xunit;

namespace Killright.UI.Tests.Theme;

[Collection(SharedApplicationResourcesCollection.Name)]
public sealed class TintedRowFillTests
{
    private const double TintOpacity = 0.2;
    private static readonly Color DarkRow = Color.FromRgb(0x25, 0x25, 0x26);
    private static readonly Color LightRow = Color.FromRgb(0xFF, 0xFF, 0xFF);
    private static readonly Color Tint = Color.FromRgb(0xAD, 0xD8, 0xE6);

    [Theory]
    [InlineData(100)]
    [InlineData(55)]
    [InlineData(10)]
    public void TintedRow_HasTheSameColourAtEverySliderSetting_AndAlphaEqualToTheSetting(int percent)
    {
        foreach (var row in new[] { DarkRow, LightRow })
        {
            var reference = TintedRowFill.Compose(row, HighlightColorCalculator.ForNewPilot(Tint, TintOpacity), 100);
            var drawn = TintedRowFill.Compose(row, HighlightColorCalculator.ForNewPilot(Tint, TintOpacity), percent);

            Assert.Equal((reference.R, reference.G, reference.B), (drawn.R, drawn.G, drawn.B));
            Assert.Equal((byte)Math.Round(255 * percent / 100d, MidpointRounding.AwayFromZero), drawn.A);
        }
    }

    [Fact]
    public void TintedRow_ColourIsTheBlendOfRowAndTintAtTheTintOpacity()
    {
        var drawn = TintedRowFill.Compose(DarkRow, HighlightColorCalculator.ForPilot(Tint, TintOpacity), 100);

        Assert.Equal(Color.FromRgb(0x40, 0x49, 0x4C), drawn);
    }

    [Theory]
    [InlineData(AppTheme.Dark)]
    [InlineData(AppTheme.Light)]
    public void HighlightTints_AreComposedOverTheRowAtTheBackgroundOpacity(AppTheme theme)
    {
        var row = theme == AppTheme.Dark ? DarkRow : LightRow;
        var hovered = new PilotReportRow { CharacterId = 1, CorporationId = 2000001, Pilot = "A" };
        var sameGroup = new PilotReportRow { CharacterId = 2, CorporationId = 2000001, Pilot = "B" };
        var related = new PilotReportRow
        {
            CharacterId = 3,
            Pilot = "C",
            GroupRelationships = new[] { new PilotRelationship(1, 3, RelationshipLinkType.Direct, 80, 90, null, null, null) }
        };
        var rows = new[] { hovered, sameGroup, related };

        RelationshipHighlightCalculator.ApplyTints(rows, hovered, _ => false, Tint, Tint, TintOpacity, theme, row, 40);

        foreach (var tinted in rows)
        {
            var brush = Assert.IsType<SolidColorBrush>(tinted.HighlightBrush);
            Assert.Equal((byte)102, brush.Color.A);
        }

        Assert.Equal(TintedRowFill.Compose(row, HighlightColorCalculator.ForPilot(Tint, TintOpacity), 40), ((SolidColorBrush)hovered.HighlightBrush!).Color);
        Assert.Equal(TintedRowFill.Compose(row, HighlightColorCalculator.ForSameGroup(Tint, TintOpacity, theme), 40), ((SolidColorBrush)sameGroup.HighlightBrush!).Color);
        Assert.Equal(TintedRowFill.Compose(row, HighlightColorCalculator.ForRelated(Tint, TintOpacity), 40), ((SolidColorBrush)related.HighlightBrush!).Color);
    }

    [Fact]
    public void HeaderAndNewPilotBrushes_FollowTheOpacityAndTheTheme_WithoutChangingTheThemeBrushes()
    {
        Sta.Run(() =>
        {
            var previousTheme = AppearanceManager.ResolvedTheme;
            var previousPercent = AppearanceManager.BackgroundOpacityPercent;
            var previousDictionaries = Application.Current.Resources.MergedDictionaries.ToArray();

            try
            {
                AppearanceManager.ApplyTheme(AppTheme.Dark);
                AppearanceManager.ApplyBackgroundOpacity(100);
                AppearanceManager.ApplyNewPilotColor("#FFADD8E6", TintOpacity);
                var resources = Application.Current.Resources;
                var themeHeader = ((SolidColorBrush)resources["Brush.Header.Background"]).Color;

                var atFull = ((SolidColorBrush)resources[AppearanceManager.MainHeaderBackgroundBrushKey]).Color;
                Assert.Equal(themeHeader, atFull);

                AppearanceManager.ApplyBackgroundOpacity(40);

                var dimmed = ((SolidColorBrush)resources[AppearanceManager.MainHeaderBackgroundBrushKey]).Color;
                Assert.Equal((themeHeader.R, themeHeader.G, themeHeader.B), (dimmed.R, dimmed.G, dimmed.B));
                Assert.Equal((byte)102, dimmed.A);
                Assert.Equal(themeHeader, ((SolidColorBrush)resources["Brush.Header.Background"]).Color);
                Assert.Equal((byte)102, ((SolidColorBrush)resources[AppearanceManager.NewPilotBrushKey]).Color.A);

                AppearanceManager.ApplyTheme(AppTheme.Light);

                var lightHeader = ((SolidColorBrush)resources["Brush.Header.Background"]).Color;
                var lightDrawn = ((SolidColorBrush)resources[AppearanceManager.MainHeaderBackgroundBrushKey]).Color;
                Assert.Equal((lightHeader.R, lightHeader.G, lightHeader.B, (byte)102), (lightDrawn.R, lightDrawn.G, lightDrawn.B, lightDrawn.A));
                Assert.Equal((byte)102, ((SolidColorBrush)resources[AppearanceManager.NewPilotBrushKey]).Color.A);
            }
            finally
            {
                AppearanceManager.ApplyTheme(previousTheme);
                AppearanceManager.ApplyBackgroundOpacity(previousPercent);

                var merged = Application.Current.Resources.MergedDictionaries;
                merged.Clear();

                foreach (var dictionary in previousDictionaries)
                    merged.Add(dictionary);
            }
        });
    }
}
