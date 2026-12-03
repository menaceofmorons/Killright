using System.Windows;
using System.Windows.Media;
using Killright.UI.UiState;
using Killright.UI.ViewModels;

namespace Killright.UI.Theme;

public static class AppearanceManager
{
    public const string NewPilotBrushKey = "Brush.Row.NewPilot";

    public const string NewPilotOpaqueBrushKey = "Brush.Row.NewPilot.Opaque";

    public const string MainWindowBackgroundBrushKey = "Brush.Main.WindowBackground";
    public const string MainGridBackgroundBrushKey = "Brush.Main.GridBackground";
    public const string MainHeaderBackgroundBrushKey = "Brush.Main.HeaderBackground";

    private static int _backgroundOpacity = BackgroundOpacityModel.Default;
    private static ResourceDictionary? _themeDictionary;
    private static string? _newPilotHex;
    private static double _newPilotOpacity;
    private static bool _newPilotApplied;
    private static ResourceDictionary? _fontTierDictionary;

    public static AppTheme ResolvedTheme { get; private set; } = AppTheme.Dark;

    public static void ApplyTheme(AppTheme requested)
    {
        var resolved = ThemeResolver.Resolve(requested, OsThemeReader.IsLightTheme());
        var dictionary = new ResourceDictionary { Source = AppearanceResourceMap.ThemeDictionaryUri(resolved) };
        Replace(ref _themeDictionary, dictionary);
        ResolvedTheme = resolved;
        RefreshBackgroundBrushes();
    }

    public static int BackgroundOpacityPercent => _backgroundOpacity;

    public static event Action? DrawnBrushesRefreshed;

    public static Color? GridRowColor =>
        Application.Current.Resources["Brush.Grid.Background"] is SolidColorBrush solid ? solid.Color : null;

    public static void ApplyNewPilotColor(string? hex, double highlightOpacity) =>
        ApplyNewPilotColor(hex, highlightOpacity, ResolvedTheme);

    public static void ApplyNewPilotColor(string? hex, double highlightOpacity, AppTheme resolvedTheme)
    {
        _newPilotHex = hex;
        _newPilotOpacity = highlightOpacity;
        _newPilotApplied = true;

        var resources = Application.Current.Resources;

        if (HighlightColorResolver.TryResolveColor(hex, resolvedTheme, out var color))
        {
            var tint = HighlightColorCalculator.ForNewPilot(color, highlightOpacity);
            resources[NewPilotBrushKey] = GridRowColor is { } rowColor
                ? TintedRowFill.ComposeBrush(rowColor, tint, _backgroundOpacity)
                : new SolidColorBrush(tint);
            resources[NewPilotOpaqueBrushKey] = new SolidColorBrush(tint);
        }
        else
        {
            resources.Remove(NewPilotBrushKey);
            var themeBrush = resources[NewPilotBrushKey];
            resources[NewPilotOpaqueBrushKey] = themeBrush;

            if (themeBrush is SolidColorBrush themeSolid && GridRowColor is { } gridColor)
                resources[NewPilotBrushKey] = TintedRowFill.ComposeBrush(gridColor, themeSolid.Color, _backgroundOpacity);
        }
    }

    public static void ApplyBackgroundOpacity(int percent)
    {
        _backgroundOpacity = BackgroundOpacityModel.Clamp(percent);
        RefreshBackgroundBrushes();
    }

    private static void RefreshBackgroundBrushes()
    {
        var resources = Application.Current.Resources;
        resources[MainWindowBackgroundBrushKey] = DrawnBackground(resources["Brush.Window.Background"]);
        resources[MainGridBackgroundBrushKey] = DrawnBackground(resources["Brush.Grid.Background"]);
        resources[MainHeaderBackgroundBrushKey] = DrawnBackground(resources["Brush.Header.Background"]);

        if (_newPilotApplied)
            ApplyNewPilotColor(_newPilotHex, _newPilotOpacity, ResolvedTheme);

        DrawnBrushesRefreshed?.Invoke();
    }

    private static Brush DrawnBackground(object? themeBrush)
    {
        var color = themeBrush is SolidColorBrush solid ? solid.Color : Colors.Transparent;
        var brush = new SolidColorBrush(BackgroundOpacityModel.ApplyToBackground(color, _backgroundOpacity));
        brush.Freeze();
        return brush;
    }

    public static void ApplyFontTier(GridFontTier tier)
    {
        var dictionary = new ResourceDictionary { Source = AppearanceResourceMap.FontTierDictionaryUri(tier) };
        Replace(ref _fontTierDictionary, dictionary);
    }

    private static void Replace(ref ResourceDictionary? previous, ResourceDictionary next)
    {
        var merged = Application.Current.Resources.MergedDictionaries;

        if (previous is not null)
        {
            var index = merged.IndexOf(previous);

            if (index >= 0)
            {
                merged[index] = next;
                previous = next;
                return;
            }
        }

        merged.Add(next);
        previous = next;
    }
}
