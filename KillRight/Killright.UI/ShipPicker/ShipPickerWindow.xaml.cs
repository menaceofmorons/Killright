using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Killright.UI.ShipPicker;

public partial class ShipPickerWindow : Window
{
    private readonly ShipPickerViewModel _viewModel;

    public ShipPickerWindow(ShipPickerViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
        Loaded += (_, _) => FilterBox.Focus();
    }

    private void Open_Click(object sender, RoutedEventArgs e)
    {
        OpenSelected();
    }

    private void ShipList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is not DependencyObject source || FindListBoxItem(source) is null)
            return;

        OpenSelected();
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape)
            return;

        e.Handled = true;
        Close();
    }

    private void OpenSelected()
    {
        var address = _viewModel.BuildLossesAddress();

        if (address is null)
            return;

        Process.Start(new ProcessStartInfo(address) { UseShellExecute = true });
        Close();
    }

    private static DependencyObject? FindListBoxItem(DependencyObject source)
    {
        var current = source;

        while (current is not null and not System.Windows.Controls.ListBoxItem)
            current = VisualTreeHelper.GetParent(current);

        return current;
    }
}
