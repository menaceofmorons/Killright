using System.Collections;
using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using Killright.Core.InfoSheet;
using Killright.Core.Scan;
using Killright.Core.UpdateCheck;
using Killright.UI.Diagnostics;
using Killright.UI.InfoSheet;
using Killright.UI.MenuModal;
using Killright.UI.Sde;
using Killright.UI.ShipPicker;
using Killright.UI.Shortcuts;
using Killright.UI.UpdateNotice;
using Killright.UI.ViewModels;
using Xunit;

namespace Killright.UI.Tests.Resources;

[Collection(SharedApplicationResourcesCollection.Name)]
public sealed class NoHardcodedUiStringsTests
{
    [Fact]
    public void ConstructedWindows_ShowOnlyResourceSetText() => UiTestHost.Run(
        host =>
        {
            var sheet = new InfoSheetViewModel(
                new PilotReportRow(),
                true,
                _ => Task.FromResult<InfoSheetTotals?>(null),
                _ => Task.FromResult<DateOnly?>(null),
                _ => Task.FromResult<PilotLastActivitySummary?>(null));
            var notice = new UpdateNoticeViewModel(
                new ReleaseInfo("9.9.9", string.Empty, new Uri("https://example.invalid/")),
                _ => { },
                _ => { });
            var main = host.CreateMainWindow();
            var windows = new DependencyObject[]
            {
                main,
                host.Track(new MenuModalWindow(main)),
                host.Track(new ShortcutsWindow()),
                host.Track(new InfoSheetWindow(sheet)),
                host.Track(new ShipPickerWindow(new ShipPickerViewModel(1, []))),
                new DiagnosticsView(),
                new SdeFirstRunLoadWindow(null!),
                new UpdateNoticeWindow(notice),
            };
            var allowed = ResourceText();
            var violations = new List<string>();

            foreach (var window in windows)
            {
                var shown = ShownText(window).ToArray();

                Assert.True(shown.Length > 0, window.GetType().Name);
                violations.AddRange(shown.Where(text => !allowed(text)).Select(text => $"{window.GetType().Name}: {text}"));
            }

            Assert.True(violations.Count == 0, "Text outside the resource set:\n" + string.Join("\n", violations));
        },
        developer: true);

    [Fact]
    public void TextWalk_ReportsALiteralThatIsNotResourceText() => Sta.Run(() =>
    {
        var panel = new StackPanel();
        panel.Children.Add(new Button { Content = "Not from the resource set" });

        Assert.Equal(["Not from the resource set"], ShownText(panel).Where(text => !ResourceText()(text)));
    });

    private static Func<string, bool> ResourceText()
    {
        var values = new ResourceManager("Killright.UI.Resources.Strings", typeof(App).Assembly)
            .GetResourceSet(CultureInfo.InvariantCulture, createIfNotExists: true, tryParents: true)!
            .Cast<DictionaryEntry>()
            .Select(entry => (string)entry.Value!)
            .ToHashSet();

        foreach (var value in values.ToArray())
        {
            var label = value.IndexOf(':') + 1;

            if (label > 0)
                values.UnionWith([value[..label], value[label..]]);
        }

        var templates = values
            .Where(value => Regex.IsMatch(value, @"\{\d") && Regex.Replace(value, @"\{[^}]*\}", string.Empty).Trim().Length > 0)
            .Select(value => new Regex(
                "^" + Regex.Replace(Regex.Escape(value), @"\\\{\d[^}]*}", ".*") + "$",
                RegexOptions.Singleline))
            .ToArray();

        return text => values.Contains(text) || templates.Any(template => template.IsMatch(text));
    }

    private static IEnumerable<string> ShownText(DependencyObject root)
    {
        foreach (var element in new[] { root }.Concat(UiTestHost.LogicalDescendants(root)))
        {
            var own = element switch
            {
                Window window => Local(window, Window.TitleProperty),
                TextBlock text => Local(text, TextBlock.TextProperty),
                Run run => Local(run, Run.TextProperty),
                HeaderedContentControl headed => Local(headed, HeaderedContentControl.HeaderProperty),
                HeaderedItemsControl headed => Local(headed, HeaderedItemsControl.HeaderProperty),
                ContentControl content => Local(content, ContentControl.ContentProperty),
                _ => null
            };

            if (!string.IsNullOrWhiteSpace(own))
                yield return own;

            if (element is HeaderedContentControl { Content: string body })
                yield return body;

            foreach (var nested in Templated(element).SelectMany(ShownText))
                yield return nested;

            if (element is DataGrid grid)
            {
                foreach (var header in grid.Columns.Select(column => column.Header).OfType<string>().Where(header => header.Length > 0))
                    yield return header;
            }
        }
    }

    private static IEnumerable<DependencyObject> Templated(DependencyObject element)
    {
        var templates = element switch
        {
            DataGrid grid => grid.Columns.OfType<DataGridTemplateColumn>().Select(column => column.CellTemplate),
            ItemsControl items => [items.ItemTemplate],
            _ => []
        };

        return templates.OfType<DataTemplate>().Select(template => template.LoadContent());
    }

    private static string? Local(DependencyObject element, DependencyProperty property) =>
        BindingOperations.IsDataBound(element, property) ? null : element.ReadLocalValue(property) as string ?? element.GetValue(property) as string;
}
