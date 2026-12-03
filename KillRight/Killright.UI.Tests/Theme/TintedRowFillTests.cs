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
    public void TintedRow_HasTheSameColourAtEverySliderSetting_AndAlphaEqualToTheSettingDownToTheFloor(int percent)
    {
        foreach (var row in new[] { DarkRow, LightRow })
        {
            var reference = TintedRowFill.Compose(row, HighlightColorCalculator.ForNewPilot(Tint, TintOpacity), 100);
            var drawn = TintedRowFill.Compose(row, HighlightColorCalculator.ForNewPilot(Tint, TintOpacity), percent);

            Assert.Equal((reference.R, reference.G, reference.B), (drawn.R, drawn.G, drawn.B));
            Assert.Equal((byte)Math.Round(255 * Math.Max(percent, TintedRowFill.TintFloorPercent) / 100d, MidpointRounding.AwayFromZero), drawn.A);
        }
    }

    [Theory]
    [InlineData(49, 128)]
    [InlineData(10, 128)]
    [InlineData(50, 128)]
    [InlineData(70, 179)]
    public void TintedRow_AlphaNeverFallsBelowTheFloor(int percent, byte expectedAlpha)
    {
        var drawn = TintedRowFill.Compose(DarkRow, HighlightColorCalculator.ForPilot(Tint, TintOpacity), percent);

        Assert.Equal(expectedAlpha, drawn.A);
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
            Assert.Equal((byte)128, brush.Color.A);
        }

        Assert.Equal(TintedRowFill.Compose(row, HighlightColorCalculator.ForPilot(Tint, TintOpacity), 40), ((SolidColorBrush)hovered.HighlightBrush!).Color);
        Assert.Equal(TintedRowFill.Compose(row, HighlightColorCalculator.ForSameGroup(Tint, TintOpacity, theme), 40), ((SolidColorBrush)sameGroup.HighlightBrush!).Color);
        Assert.Equal(TintedRowFill.Compose(row, HighlightColorCalculator.ForRelated(Tint, TintOpacity), 40), ((SolidColorBrush)related.HighlightBrush!).Color);
    }

    [Fact]
    public void UnclassifiedRow_KeepsANullBrush()
    {
        var hovered = new PilotReportRow { CharacterId = 1, Pilot = "A" };
        var stranger = new PilotReportRow { CharacterId = 9, Pilot = "Z" };

        RelationshipHighlightCalculator.ApplyTints(new[] { hovered, stranger }, hovered, _ => false, Tint, Tint, TintOpacity, AppTheme.Dark, DarkRow, 40);

        Assert.NotNull(hovered.HighlightBrush);
        Assert.Null(stranger.HighlightBrush);
    }

    [Fact]
    public void DrawnBrushesRefreshed_FiresOnOpacityAndThemeChanges()
    {
        Sta.Run(() =>
        {
            var previousTheme = AppearanceManager.ResolvedTheme;
            var previousPercent = AppearanceManager.BackgroundOpacityPercent;
            var previousDictionaries = Application.Current.Resources.MergedDictionaries.ToArray();
            var count = 0;
            void Handler() => count++;
            AppearanceManager.DrawnBrushesRefreshed += Handler;

            try
            {
                AppearanceManager.ApplyBackgroundOpacity(70);
                Assert.Equal(1, count);

                AppearanceManager.ApplyTheme(AppTheme.Dark);
                Assert.Equal(2, count);
            }
            finally
            {
                AppearanceManager.DrawnBrushesRefreshed -= Handler;
                AppearanceManager.ApplyTheme(previousTheme);
                AppearanceManager.ApplyBackgroundOpacity(previousPercent);

                var merged = Application.Current.Resources.MergedDictionaries;
                merged.Clear();

                foreach (var dictionary in previousDictionaries)
                    merged.Add(dictionary);
            }
        });
    }

    [Theory]
    [InlineData(AppTheme.Dark, 0x31, 0x31, 0x33, 0x25, 0x25, 0x26)]
    [InlineData(AppTheme.Light, 0xEC, 0xEC, 0xEC, 0xFF, 0xFF, 0xFF)]
    public void DefaultNewPilotRow_FollowsTheOpacity_AndTheOpaqueKeyStaysAtTheThemeColour(
        AppTheme theme, byte tr, byte tg, byte tb, byte gr, byte gg, byte gb)
    {
        Sta.Run(() =>
        {
            var previousTheme = AppearanceManager.ResolvedTheme;
            var previousPercent = AppearanceManager.BackgroundOpacityPercent;
            var previousDictionaries = Application.Current.Resources.MergedDictionaries.ToArray();

            try
            {
                var themeColour = Color.FromRgb(tr, tg, tb);
                var grid = Color.FromRgb(gr, gg, gb);
                AppearanceManager.ApplyTheme(theme);
                AppearanceManager.ApplyNewPilotColor(null, TintOpacity);
                var resources = Application.Current.Resources;

                foreach (var percent in new[] { 100, 55, 10 })
                {
                    AppearanceManager.ApplyBackgroundOpacity(percent);

                    var row = ((SolidColorBrush)resources[AppearanceManager.NewPilotBrushKey]).Color;
                    Assert.Equal(TintedRowFill.Compose(grid, themeColour, percent), row);
                    Assert.Equal(themeColour, ((SolidColorBrush)resources[AppearanceManager.NewPilotOpaqueBrushKey]).Color);
                }
            }
            finally
            {
                AppearanceManager.ApplyNewPilotColor(null, TintOpacity);
                AppearanceManager.ApplyTheme(previousTheme);
                AppearanceManager.ApplyBackgroundOpacity(previousPercent);

                var merged = Application.Current.Resources.MergedDictionaries;
                merged.Clear();

                foreach (var dictionary in previousDictionaries)
                    merged.Add(dictionary);
            }
        });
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
                Assert.True(HighlightColorResolver.TryResolveColor("#FFADD8E6", AppTheme.Dark, out var darkColor));
                var tint = HighlightColorCalculator.ForNewPilot(darkColor, TintOpacity);
                var darkGrid = ((SolidColorBrush)resources["Brush.Grid.Background"]).Color;
                Assert.Equal(TintedRowFill.Compose(darkGrid, tint, 40), ((SolidColorBrush)resources[AppearanceManager.NewPilotBrushKey]).Color);
                Assert.Equal(tint, ((SolidColorBrush)resources[AppearanceManager.NewPilotOpaqueBrushKey]).Color);

                AppearanceManager.ApplyBackgroundOpacity(100);
                Assert.Equal(TintedRowFill.Compose(darkGrid, tint, 100), ((SolidColorBrush)resources[AppearanceManager.NewPilotBrushKey]).Color);
                AppearanceManager.ApplyBackgroundOpacity(40);

                AppearanceManager.ApplyTheme(AppTheme.Light);

                var lightHeader = ((SolidColorBrush)resources["Brush.Header.Background"]).Color;
                var lightDrawn = ((SolidColorBrush)resources[AppearanceManager.MainHeaderBackgroundBrushKey]).Color;
                Assert.Equal((lightHeader.R, lightHeader.G, lightHeader.B, (byte)102), (lightDrawn.R, lightDrawn.G, lightDrawn.B, lightDrawn.A));
                var lightGrid = ((SolidColorBrush)resources["Brush.Grid.Background"]).Color;
                Assert.True(HighlightColorResolver.TryResolveColor("#FFADD8E6", AppTheme.Light, out var lightColor));
                var lightTint = HighlightColorCalculator.ForNewPilot(lightColor, TintOpacity);
                Assert.Equal(TintedRowFill.Compose(lightGrid, lightTint, 40), ((SolidColorBrush)resources[AppearanceManager.NewPilotBrushKey]).Color);
                Assert.Equal(lightTint, ((SolidColorBrush)resources[AppearanceManager.NewPilotOpaqueBrushKey]).Color);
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
