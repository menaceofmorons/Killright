using System.Windows;

namespace Killright.UI.UpdateNotice;

public partial class UpdateNoticeWindow : Window
{
    private readonly UpdateNoticeViewModel _viewModel;

    public UpdateNoticeWindow(UpdateNoticeViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        HeadingTextBlock.Text = viewModel.Heading;
        NotesTextBox.Text = viewModel.Notes;
        viewModel.CloseRequested += Close;
    }

    private void Skip_Click(object sender, RoutedEventArgs e) => _viewModel.Skip();

    private void Close_Click(object sender, RoutedEventArgs e) => _viewModel.Close();

    private void PageLink_Click(object sender, RoutedEventArgs e) => _viewModel.OpenLink();
}
