using Killright.UI.Resources;

namespace Killright.UI.MenuModal;

public sealed record HighlightSwatch(string Name, string DarkHex, string LightHex);

public static class HighlightSwatchPalette
{
    public static readonly IReadOnlyList<HighlightSwatch> Swatches = new[]
    {
        new HighlightSwatch(UiText.HighlightColourBlue, "#FFADD8E6", "#FF5B9BD5"),
        new HighlightSwatch(UiText.HighlightColourGreen, "#FF90EE90", "#FF5CB85C"),
        new HighlightSwatch(UiText.HighlightColourPurple, "#FFD8B4FE", "#FFA77BDB"),
        new HighlightSwatch(UiText.HighlightColourOrange, "#FFFFCC80", "#FFF0A040"),
        new HighlightSwatch(UiText.HighlightColourPink, "#FFF8BBD0", "#FFE57399"),
        new HighlightSwatch(UiText.HighlightColourYellow, "#FFFFF59D", "#FFE0C030"),
        new HighlightSwatch(UiText.HighlightColourTeal, "#FFA0E7E5", "#FF3FB5B0"),
        new HighlightSwatch(UiText.HighlightColourGray, "#FFD0D0D0", "#FFA8A8A8")
    };
}
