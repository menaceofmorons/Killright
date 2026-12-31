using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using Killright.UI.Theme;
using Killright.UI.UiState;
using Xunit;

namespace Killright.UI.Tests.Theme;

[Collection(SharedApplicationResourcesCollection.Name)]
public sealed class ChromeStylesTests
{
    private static readonly DependencyProperty[] BrushProperties =
    {
        Control.BackgroundProperty, Control.ForegroundProperty, Control.BorderBrushProperty,
        Border.BackgroundProperty, Border.BorderBrushProperty, Panel.BackgroundProperty,
        TextBlock.ForegroundProperty, Shape.FillProperty, Shape.StrokeProperty,
    };

    [Theory]
    [InlineData(typeof(TabControl))]
    [InlineData(typeof(TabItem))]
    [InlineData(typeof(Button))]
    [InlineData(typeof(CheckBox))]
    [InlineData(typeof(TextBox))]
    [InlineData(typeof(ComboBox))]
    [InlineData(typeof(ComboBoxItem))]
    [InlineData(typeof(ListBox))]
    [InlineData(typeof(ListBoxItem))]
    [InlineData(typeof(ScrollBar))]
    [InlineData(typeof(DataGrid))]
    [InlineData(typeof(DataGridColumnHeader))]
    [InlineData(typeof(DataGridRow))]
    [InlineData(typeof(DataGridCell))]
    public void ChromeStyles_StyleEveryStockControlFromThemeBrushes(Type type) => Sta.Run(() =>
    {
        var chrome = Chrome();
        Assert.IsType<System.Windows.Style>(chrome[type]);
        var theme = new ResourceDictionary { Source = AppearanceResourceMap.ThemeDictionaryUri(AppTheme.Dark) };
        var sentinels = new ResourceDictionary();

        foreach (var key in theme.Keys.OfType<string>().Where(key => key.StartsWith("Brush.", StringComparison.Ordinal)))
            sentinels[key] = new SolidColorBrush(Colors.Magenta);

        var host = new Border();
        host.Resources.MergedDictionaries.Add(sentinels);
        host.Resources.MergedDictionaries.Add(chrome);
        var control = (Control)Activator.CreateInstance(type)!;
        host.Child = control;
        host.Measure(new Size(200, 200));
        control.ApplyTemplate();

        var used = new[] { (DependencyObject)control }
            .Concat(VisualDescendants(control))
            .SelectMany(element => BrushProperties.Select(element.GetValue));

        Assert.Contains(used, value => sentinels.Values.Cast<object>().Contains(value));
    });

    [Fact]
    public void ChromeStyles_UseNoHardCodedColours() => Sta.Run(() =>
    {
        var chrome = Chrome();
        var styles = chrome.Values.OfType<System.Windows.Style>().ToArray();
        var literals = new List<string>();

        Assert.NotEmpty(styles);

        foreach (var style in styles)
        {
            var setters = style.Setters.Concat(style.Triggers.SelectMany(SettersOf)).OfType<Setter>().ToList();

            foreach (var template in setters.Select(setter => setter.Value).OfType<ControlTemplate>().ToArray())
            {
                setters.AddRange(template.Triggers.SelectMany(SettersOf).OfType<Setter>());
                var root = (DependencyObject)template.LoadContent();

                foreach (var element in new[] { root }.Concat(UiTestHost.LogicalDescendants(root)))
                {
                    literals.AddRange(BrushProperties
                        .Select(element.ReadLocalValue)
                        .Where(IsLiteralColour)
                        .Select(value => $"{style.TargetType.Name} template {element.GetType().Name}: {value}"));
                }
            }

            literals.AddRange(setters
                .Where(setter => IsLiteralColour(setter.Value))
                .Select(setter => $"{style.TargetType.Name} {setter.Property.Name}: {setter.Value}"));
        }

        Assert.Empty(literals);
    });

    private static ResourceDictionary Chrome() =>
        new() { Source = new Uri("pack://application:,,,/Killright.UI;component/Theme/ChromeStyles.xaml") };

    private static IEnumerable<SetterBase> SettersOf(TriggerBase trigger) => trigger switch
    {
        Trigger simple => simple.Setters,
        MultiTrigger multiple => multiple.Setters,
        DataTrigger data => data.Setters,
        MultiDataTrigger multipleData => multipleData.Setters,
        _ => []
    };

    private static bool IsLiteralColour(object? value) =>
        value is Color || (value is SolidColorBrush brush && brush.Color != Colors.Transparent);

    private static IEnumerable<DependencyObject> VisualDescendants(DependencyObject root)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            yield return child;

            foreach (var nested in VisualDescendants(child))
                yield return nested;
        }
    }
}
