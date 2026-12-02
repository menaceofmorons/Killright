using System.Windows.Media;

namespace Killright.UI.UiState;

public static class BackgroundOpacityModel
{
    public const int Minimum = 10;

    public const int Maximum = 100;

    public const int Default = 100;

    public static int Clamp(int percent) => Math.Clamp(percent, Minimum, Maximum);

    public static Color ApplyToBackground(Color opaque, int percent)
    {
        var factor = Clamp(percent) / (double)Maximum;
        var alpha = (byte)Math.Round(opaque.A * factor, MidpointRounding.AwayFromZero);
        return Color.FromArgb(alpha, opaque.R, opaque.G, opaque.B);
    }
}
