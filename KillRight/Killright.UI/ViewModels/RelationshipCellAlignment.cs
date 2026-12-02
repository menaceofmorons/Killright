using System.Windows;

namespace Killright.UI.ViewModels;

public static class RelationshipCellAlignment
{
    private const double GlyphGap = 4;

    public static bool HasGlyph(string? confidenceBand) => !string.IsNullOrEmpty(confidenceBand);

    public static Visibility GlyphVisibility(string? confidenceBand) =>
        HasGlyph(confidenceBand) ? Visibility.Visible : Visibility.Collapsed;

    public static Thickness StrengthMargin(string? confidenceBand) =>
        HasGlyph(confidenceBand) ? new Thickness(0, 0, GlyphGap, 0) : new Thickness(0);
}
