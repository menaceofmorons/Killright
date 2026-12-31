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
            var allowed = ResourceTextMatcher.Create();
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

        Assert.Equal(["Not from the resource set"], ShownText(panel).Where(text => !ResourceTextMatcher.Create()(text)));
    });

    [Theory]
    [InlineData("Show the Threat band")]
    [InlineData("Reload the graph")]
    [InlineData("Pilot/System")]
    [InlineData("Ships (all)")]
    public void ResourceCheck_TextThatOnlyFitsAWordlessTemplate_IsReported(string literal) =>
        Assert.False(ResourceTextMatcher.Create()(literal));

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
