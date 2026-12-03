using System.Windows.Media;
using Killright.UI.Configuration;
using Killright.UI.ViewModels;
using Xunit;

namespace Killright.UI.Tests.ViewModels;

public sealed class NewPilotTintVisibilityTests
{
    private static readonly Color PilotColor = Color.FromRgb(0xAD, 0xD8, 0xE6);
    private static readonly Color RelatedColor = Color.FromRgb(0x90, 0xEE, 0x90);
    private const double Opacity = 0.2;

    private static (PilotReportRow Hovered, PilotReportRow Group, PilotReportRow NewUnrelated, PilotReportRow[] Rows) Build()
    {
        var hovered = new PilotReportRow { CharacterId = 1, CorporationId = 2000001 };
        var group = new PilotReportRow { CharacterId = 2, CorporationId = 2000001, IsNewPilot = true };
        var newUnrelated = new PilotReportRow { CharacterId = 3, CorporationId = 2000003, IsNewPilot = true };
        var oldUnrelated = new PilotReportRow { CharacterId = 4, CorporationId = 2000004 };
        return (hovered, group, newUnrelated, new[] { hovered, group, newUnrelated, oldUnrelated });
    }

    private static void Show(PilotReportRow[] rows, PilotReportRow pilot) =>
        RelationshipHighlightCalculator.Apply(rows, pilot, _ => false, RelationshipConfidenceBandSetting.Defaults, PilotColor, RelatedColor, Opacity);

    [Fact]
    public void BeforeHighlight_NewPilotRowsShowTint()
    {
        var (_, group, newUnrelated, _) = Build();

        Assert.Equal(RowBackgroundKind.NewPilot, group.RowBackgroundKind);
        Assert.Equal(RowBackgroundKind.NewPilot, newUnrelated.RowBackgroundKind);
    }

    [Fact]
    public void HighlightShowing_HidesNewPilotTintOnEveryRow()
    {
        var (hovered, group, newUnrelated, rows) = Build();
        hovered.IsNewPilot = true;

        Show(rows, hovered);

        Assert.Equal(RowBackgroundKind.Highlight, hovered.RowBackgroundKind);
        Assert.Equal(RowBackgroundKind.Highlight, group.RowBackgroundKind);
        Assert.Equal(RowBackgroundKind.None, newUnrelated.RowBackgroundKind);
    }

    [Fact]
    public void HighlightCleared_RestoresTintOnEveryNewPilotRow()
    {
        var (hovered, group, newUnrelated, rows) = Build();
        Show(rows, hovered);

        RelationshipHighlightCalculator.Clear(rows);

        Assert.Equal(RowBackgroundKind.NewPilot, group.RowBackgroundKind);
        Assert.Equal(RowBackgroundKind.NewPilot, newUnrelated.RowBackgroundKind);
    }

    [Fact]
    public void RefreshWhileHeld_KeepsTintHidden()
    {
        var (hovered, _, newUnrelated, rows) = Build();
        Show(rows, hovered);
        Show(rows, hovered);

        Assert.Equal(RowBackgroundKind.None, newUnrelated.RowBackgroundKind);
    }

    [Fact]
    public void HighlightOff_WithPilotStillHeld_ShowsTint()
    {
        var (hovered, _, newUnrelated, rows) = Build();
        Show(rows, hovered);

        RelationshipHighlightCalculator.ApplyTints(rows, new PilotReportRow(), _ => false, PilotColor, RelatedColor, Opacity);

        Assert.Equal(RowBackgroundKind.NewPilot, newUnrelated.RowBackgroundKind);
    }

    [Fact]
    public void NoNewPilots_RowsStayNone()
    {
        var (hovered, _, _, rows) = Build();
        foreach (var row in rows)
            row.IsNewPilot = false;

        Show(rows, hovered);
        RelationshipHighlightCalculator.Clear(rows);

        Assert.All(rows, row => Assert.Equal(RowBackgroundKind.None, row.RowBackgroundKind));
    }
}
