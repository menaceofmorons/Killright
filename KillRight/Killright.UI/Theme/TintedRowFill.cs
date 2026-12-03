using System.Windows.Media;
using Killright.UI.UiState;

namespace Killright.UI.Theme;

public static class TintedRowFill
{
    public const int TintFloorPercent = 50;

    public static Color Compose(Color rowColor, Color tint, int backgroundPercent)
    {
        var strength = tint.A / 255d;
        var blended = Color.FromArgb(
            rowColor.A,
            Mix(rowColor.R, tint.R, strength),
            Mix(rowColor.G, tint.G, strength),
            Mix(rowColor.B, tint.B, strength));

        return BackgroundOpacityModel.ApplyToBackground(blended, Math.Max(backgroundPercent, TintFloorPercent));
    }

    public static SolidColorBrush ComposeBrush(Color rowColor, Color tint, int backgroundPercent)
    {
        var brush = new SolidColorBrush(Compose(rowColor, tint, backgroundPercent));
        brush.Freeze();
        return brush;
    }

    private static byte Mix(byte row, byte tint, double strength) =>
        (byte)Math.Round(row + (tint - row) * strength, MidpointRounding.AwayFromZero);
}
