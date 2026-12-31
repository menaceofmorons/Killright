using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Killright.Core.InfoSheet;
using Killright.Core.Scan;
using Killright.UI.InfoSheet;
using Killright.UI.MenuModal;
using Killright.UI.Resources;
using Killright.UI.ShipPicker;
using Killright.UI.UiState;
using Killright.UI.Shortcuts;
using Killright.UI.Theme;
using Killright.UI.ViewModels;
using Xunit;

namespace Killright.UI.Tests.MenuModal;

[Collection(SharedApplicationResourcesCollection.Name)]
public sealed class ConfigTabLayoutTests
{
    private static readonly string[] MovedControls =
    {
        "ThemeComboBox", "FontTierComboBox", "PilotSwatchButton", "RelatedSwatchButton", "NewPilotSwatchButton",
    };

    [Fact]
    public void MenuModal_TabListIsConfigColumnsIgnoreListDeveloper() => UiTestHost.Run(host =>
    {
        var menu = Menu(host);

        Assert.Equal(
            new object[] { UiText.MenuTabConfig, UiText.MenuTabColumns, UiText.MenuTabIgnoreList, UiText.MenuTabDeveloper },
            Tabs(menu).Items.OfType<TabItem>().Select(tab => tab.Header).ToArray());
    });

    [Fact]
    public void MenuModal_ThemeFontTierAndColourControlsSitInTheConfigTab() => UiTestHost.Run(host =>
    {
        var menu = Menu(host);
        var config = (DependencyObject)((TabItem)Tabs(menu).Items[0]).Content;
        var inConfig = UiTestHost.LogicalDescendants(config).ToArray();

        foreach (var name in MovedControls)
            Assert.Contains(menu.FindName(name), inConfig);
    });

    [Fact]
    public void MenuModal_ThemeAndFontTierShareARowAndColoursFollowOnTheNext() => UiTestHost.Run(host =>
    {
        var menu = Menu(host);
        var theme = (ComboBox)menu.FindName("ThemeComboBox");
        var tier = (ComboBox)menu.FindName("FontTierComboBox");
        var options = (Grid)menu.FindName("OptionsRow");
        var colours = (StackPanel)menu.FindName("ColoursRow");

        Assert.InRange(theme.Width, 1, 173);
        Assert.InRange(tier.Width, 1, 173);
        Assert.Contains(theme, UiTestHost.LogicalDescendants(options));
        Assert.Contains(tier, UiTestHost.LogicalDescendants(options));

        foreach (var name in MovedControls.Skip(2))
            Assert.Contains((DependencyObject)menu.FindName(name), UiTestHost.LogicalDescendants(colours));

        var rows = ((Panel)options.Parent).Children;
        Assert.True(rows.IndexOf(options) < rows.IndexOf(colours));
    });

    [Fact]
    public void MenuModal_ChoosingAThemeOrFontTierPreviewsItAtOnce() => UiTestHost.Run(host =>
    {
        var menu = Menu(host);
        var theme = (ComboBox)menu.FindName("ThemeComboBox");
        var tier = (ComboBox)menu.FindName("FontTierComboBox");

        theme.SelectedItem = theme.Items.OfType<ComboBoxItem>().Single(item => (string)item.Tag == "Light");

        Assert.Equal(AppTheme.Light, AppearanceManager.ResolvedTheme);

        tier.SelectedItem = tier.Items.OfType<ComboBoxItem>().Single(item => (string)item.Tag == "Large");
        var large = (double)Application.Current.Resources["GridRowHeight"];
        tier.SelectedItem = tier.Items.OfType<ComboBoxItem>().Single(item => (string)item.Tag == "Tiny");

        Assert.True((double)Application.Current.Resources["GridRowHeight"] < large);
    });

    [Theory]
    [InlineData(AppTheme.Light)]
    [InlineData(AppTheme.Dark)]
    public void SecondaryWindows_TakeTheirColoursFromTheThemeBrushes(AppTheme theme) => UiTestHost.Run(host =>
    {
        AppearanceManager.ApplyTheme(theme);

        foreach (var window in new Window[] { Menu(host), host.Track(new ShortcutsWindow()) })
        {
            Assert.Same(Application.Current.FindResource("Brush.Window.Background"), window.Background);
            Assert.Same(Application.Current.FindResource("Brush.Text.Primary"), window.Foreground);
        }
    });

    [Fact]
    public void SecondaryWindows_MergeTheThemedChromeStyles() => UiTestHost.Run(host =>
    {
        var sheet = new InfoSheetViewModel(
            new PilotReportRow(),
            false,
            _ => Task.FromResult<InfoSheetTotals?>(null),
            _ => Task.FromResult<DateOnly?>(null),
            _ => Task.FromResult<PilotLastActivitySummary?>(null));
        var windows = new Window[]
        {
            Menu(host),
            host.Track(new ShortcutsWindow()),
            host.Track(new InfoSheetWindow(sheet)),
            host.Track(new ShipPickerWindow(new ShipPickerViewModel(1, []))),
        };

        foreach (var window in windows)
        {
            Assert.Contains(
                window.Resources.MergedDictionaries,
                dictionary => dictionary.Source?.OriginalString.EndsWith("Theme/ChromeStyles.xaml", StringComparison.Ordinal) == true);
        }
    });

    private static MenuModalWindow Menu(UiTestHost host) => host.Track(new MenuModalWindow(host.CreateMainWindow()));

    private static TabControl Tabs(MenuModalWindow menu) => (TabControl)menu.FindName("MenuTabControl");
}
