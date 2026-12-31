using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Killright.Core.Scan;
using Killright.Shared;
using Killright.UI.Diagnostics;
using Killright.UI.Resources;
using Killright.UI.Shortcuts;
using Killright.UI.Theme;
using Killright.UI.UiState;
using Killright.UI.ViewModels;

namespace Killright.UI.MenuModal;

public partial class MenuModalWindow : Window
{
    private const double DefaultWidth = 420;
    private const double DefaultHeight = 440;
    private const double DeveloperTabWidth = 1100;
    private const double DeveloperTabHeight = 760;
    private const double IgnoreListTabWidth = 640;
    private const double IgnoreListTabHeight = 420;

    private readonly MainWindow _owner;
    private UiStateModel _workingState;
    private bool _workingSkipBackupOnClose;
    private bool _initializing = true;
    private bool _committed;
    private readonly BackgroundOpacityPreview _opacityPreview = new(
        AppearanceManager.ApplyBackgroundOpacity,
        () => App.UiState.Current.BackgroundOpacityPercent);
    private bool _settingIgnoreEntryFromGrid;
    private long? _pendingKnownEntityId;

    public MenuModalWindow(MainWindow owner)
    {
        _owner = owner;
        InitializeComponent();
        _workingState = App.UiState.Current;
        _workingSkipBackupOnClose = App.SkipBackupOnClose;
        AlwaysOnTopCheckBox.IsChecked = _workingState.AlwaysOnTop;
        SkipBackupOnCloseCheckBox.IsChecked = _workingSkipBackupOnClose;
        CheckForUpdatesCheckBox.IsChecked = _workingState.CheckForUpdates;
        ResetMineButton.IsEnabled = _workingState.UserDefault is not null;
        SelectComboBoxItem(ThemeComboBox, _workingState.Theme.ToString());
        SelectComboBoxItem(FontTierComboBox, _workingState.GridFontTier.ToString());
        ShowBackgroundOpacity();
        RefreshColumnsList();
        RefreshPilotSwatches();
        RefreshRelatedSwatches();
        RefreshNewPilotSwatches();
        SelectComboBoxItem(IgnoreTypeComboBox, IgnoreEntryType.Pilot.ToString());
        RefreshIgnoreList();
        PilotsFromGridDataGrid.ItemsSource = _owner.Pilots;
        DeveloperTabItem.Content = App.DeveloperFlag.CreateIfPresent(() => new DiagnosticsView());
        DeveloperTabItem.Visibility = App.DeveloperFlag.IsRevealed(_workingState) ? Visibility.Visible : Visibility.Collapsed;
        MenuTabControl.SelectedIndex = 0;
        _initializing = false;

        Loaded += MenuModalWindow_Loaded;
    }

    private void MenuModalWindow_Loaded(object sender, RoutedEventArgs e)
    {
        MenuTabControl.SelectedIndex = 0;
    }

    private void AlwaysOnTop_Changed(object sender, RoutedEventArgs e)
    {
        _workingState = _workingState with { AlwaysOnTop = AlwaysOnTopCheckBox.IsChecked == true };
        _owner.Topmost = _workingState.AlwaysOnTop;
    }

    private void CheckForUpdates_Changed(object sender, RoutedEventArgs e)
    {
        if (_initializing)
            return;

        _workingState = _workingState with { CheckForUpdates = CheckForUpdatesCheckBox.IsChecked == true };
    }

    private void Theme_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_initializing || ThemeComboBox.SelectedItem is not ComboBoxItem item)
            return;

        var theme = Enum.Parse<AppTheme>((string)item.Tag);
        _workingState = _workingState with { Theme = theme };
        AppearanceManager.ApplyTheme(theme);
        RefreshAllSwatches();
    }

    private void FontTier_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_initializing || FontTierComboBox.SelectedItem is not ComboBoxItem item)
            return;

        var tier = Enum.Parse<GridFontTier>((string)item.Tag);
        _workingState = _workingState with { GridFontTier = tier };
        AppearanceManager.ApplyFontTier(tier);
    }

    private void BackgroundOpacity_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_initializing)
            return;

        var percent = _opacityPreview.Preview((int)Math.Round(e.NewValue));
        _workingState = _workingState with { BackgroundOpacityPercent = percent };
        BackgroundOpacityValueText.Text = UiText.FormatPercent(percent);
    }

    private void ShowBackgroundOpacity()
    {
        var wasInitializing = _initializing;
        _initializing = true;
        BackgroundOpacitySlider.Value = _workingState.BackgroundOpacityPercent;
        BackgroundOpacityValueText.Text = UiText.FormatPercent(_workingState.BackgroundOpacityPercent);
        _initializing = wasInitializing;
        _opacityPreview.Preview(_workingState.BackgroundOpacityPercent);
    }

    private void RefreshPilotSwatches()
    {
        HighlightSwatchPanelBuilder.ApplyChip(PilotSwatchChip, _workingState.PilotHighlightColorHex, AppearanceManager.ResolvedTheme);
        HighlightSwatchPanelBuilder.Build(PilotSwatchPanel, _workingState.PilotHighlightColorHex, AppearanceManager.ResolvedTheme, hex =>
        {
            _workingState = _workingState with { PilotHighlightColorHex = hex };
            PilotSwatchPopup.IsOpen = false;
            RefreshPilotSwatches();
        });
    }

    private void RefreshRelatedSwatches()
    {
        HighlightSwatchPanelBuilder.ApplyChip(RelatedSwatchChip, _workingState.RelatedHighlightColorHex, AppearanceManager.ResolvedTheme);
        HighlightSwatchPanelBuilder.Build(RelatedSwatchPanel, _workingState.RelatedHighlightColorHex, AppearanceManager.ResolvedTheme, hex =>
        {
            _workingState = _workingState with { RelatedHighlightColorHex = hex };
            RelatedSwatchPopup.IsOpen = false;
            RefreshRelatedSwatches();
        });
    }

    private void RefreshNewPilotSwatches()
    {
        void Select(string? hex)
        {
            _workingState = _workingState with { NewPilotColorHex = hex };
            _owner.ApplyPreviewNewPilotColor(hex);
            NewPilotSwatchPopup.IsOpen = false;
            RefreshNewPilotSwatches();
        }

        HighlightSwatchPanelBuilder.ApplyChip(NewPilotSwatchChip, _workingState.NewPilotColorHex, AppearanceManager.ResolvedTheme);
        HighlightSwatchPanelBuilder.Build(NewPilotSwatchPanel, _workingState.NewPilotColorHex, AppearanceManager.ResolvedTheme, hex => Select(hex), () => Select(null));
    }

    private void PilotSwatchButton_Click(object sender, RoutedEventArgs e) => PilotSwatchPopup.IsOpen = true;

    private void RelatedSwatchButton_Click(object sender, RoutedEventArgs e) => RelatedSwatchPopup.IsOpen = true;

    private void NewPilotSwatchButton_Click(object sender, RoutedEventArgs e) => NewPilotSwatchPopup.IsOpen = true;

    private void RefreshAllSwatches()
    {
        RefreshPilotSwatches();
        RefreshRelatedSwatches();
        RefreshNewPilotSwatches();
    }

    private void ColumnVisibility_Changed(object sender, RoutedEventArgs e)
    {
        if (_initializing || sender is not CheckBox { DataContext: ColumnRow row })
            return;

        if (row.Id == ColumnIds.Pilot)
            return;

        var isVisible = ((CheckBox)sender).IsChecked == true;

        _workingState = _workingState with
        {
            Columns = _workingState.Columns
                .Select(column => column.Id == row.Id ? column with { Visible = isVisible } : column)
                .ToList()
        };

        _owner.ApplyPreviewColumns(_workingState);
    }

    private ColumnRow? _draggedRow;
    private Point _dragStartPoint;

    private void DragHandle_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _dragStartPoint = e.GetPosition(null);
        _draggedRow = ((FrameworkElement)sender).DataContext as ColumnRow;
    }

    private void DragHandle_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (_draggedRow is null || e.LeftButton != MouseButtonState.Pressed)
            return;

        var current = e.GetPosition(null);

        if (Math.Abs(current.X - _dragStartPoint.X) < SystemParameters.MinimumHorizontalDragDistance
            && Math.Abs(current.Y - _dragStartPoint.Y) < SystemParameters.MinimumVerticalDragDistance)
            return;

        var row = _draggedRow;
        _draggedRow = null;
        DragDrop.DoDragDrop((DependencyObject)sender, row, DragDropEffects.Move);
    }

    private void ColumnsListBox_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(typeof(ColumnRow)) ? DragDropEffects.Move : DragDropEffects.None;
        e.Handled = true;
    }

    private void ColumnsListBox_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(typeof(ColumnRow)) is not ColumnRow draggedRow)
            return;

        var targetRow = FindRowUnderMouse(e.GetPosition(ColumnsListBox));

        if (targetRow is null || targetRow.Id == draggedRow.Id)
            return;

        var ordered = _workingState.Columns.OrderBy(column => column.DisplayIndex).ToList();
        var fromIndex = ordered.FindIndex(column => column.Id == draggedRow.Id);
        var toIndex = ordered.FindIndex(column => column.Id == targetRow.Id);

        if (fromIndex < 0 || toIndex < 0)
            return;

        var moved = ordered[fromIndex];
        ordered.RemoveAt(fromIndex);
        ordered.Insert(toIndex, moved);

        _workingState = _workingState with
        {
            Columns = ordered.Select((column, position) => column with { DisplayIndex = position }).ToList()
        };

        _owner.ApplyPreviewColumns(_workingState);
        RefreshColumnsList();
    }

    private ColumnRow? FindRowUnderMouse(Point position)
    {
        if (FindAncestorOrSelf<ListBoxItem>(ColumnsListBox.InputHitTest(position) as DependencyObject) is not { } item)
            return null;

        return item.DataContext as ColumnRow;
    }

    private static T? FindAncestorOrSelf<T>(DependencyObject? current) where T : DependencyObject
    {
        while (current is not null)
        {
            if (current is T match)
                return match;

            current = VisualTreeHelper.GetParent(current);
        }

        return null;
    }

    private void RefreshColumnsList()
    {
        var catalogById = UiStateDefaults.ColumnCatalog.ToDictionary(catalogEntry => catalogEntry.Id);

        ColumnsListBox.ItemsSource = UiStateDefaults
            .ListedColumns(_workingState.Columns, App.DeveloperFlag.IsRevealed(_workingState))
            .Select(column => new ColumnRow
            {
                Id = column.Id,
                Label = catalogById[column.Id].Label,
                IsVisible = column.Visible,
                CanHide = column.Id != ColumnIds.Pilot,
                IsShort = column.ShortTitle && ColumnTitles.HasShortTitle(column.Id),
                ShortVisibility = ColumnTitles.HasShortTitle(column.Id) ? Visibility.Visible : Visibility.Collapsed
            })
            .ToList();
    }

    private void ColumnShort_Changed(object sender, RoutedEventArgs e)
    {
        if (_initializing || sender is not CheckBox { DataContext: ColumnRow row } checkBox)
            return;

        ApplyShortTitles(ColumnShortTitleEditor.SetOne(_workingState.Columns, row.Id, checkBox.IsChecked == true), refreshList: false);
    }

    private void AllShort_Click(object sender, RoutedEventArgs e) =>
        ApplyShortTitles(ColumnShortTitleEditor.SetAll(_workingState.Columns, true), refreshList: true);

    private void AllFull_Click(object sender, RoutedEventArgs e) =>
        ApplyShortTitles(ColumnShortTitleEditor.SetAll(_workingState.Columns, false), refreshList: true);

    private void ApplyShortTitles(IReadOnlyList<ColumnState> columns, bool refreshList)
    {
        _workingState = _workingState with { Columns = columns };
        _owner.ApplyPreviewColumns(_workingState);

        if (refreshList)
            RefreshColumnsList();
    }

    private sealed class ColumnRow
    {
        public string Id { get; init; } = string.Empty;
        public string Label { get; init; } = string.Empty;
        public bool IsVisible { get; init; }
        public bool CanHide { get; init; }
        public bool IsShort { get; init; }
        public Visibility ShortVisibility { get; init; }
    }

    private void RefreshIgnoreList()
    {
        IgnoreListDataGrid.ItemsSource = _workingState.IgnoreListEntries
            .OrderBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
            .Select(entry => new IgnoreListRow
            {
                Id = entry.Id,
                Type = entry.Type,
                Name = entry.Name,
                TypeLabel = entry.Type == IgnoreEntryType.Corporation ? UiText.MenuIgnoreListTypeCorp : UiText.EntityTypeName(entry.Type)
            })
            .ToList();
    }

    private sealed class IgnoreListRow
    {
        public long Id { get; init; }
        public IgnoreEntryType Type { get; init; }
        public string Name { get; init; } = string.Empty;
        public string TypeLabel { get; init; } = string.Empty;
    }

    private void ShowIgnoreListMessage(string message)
    {
        IgnoreListMessageTextBlock.Text = message;
    }

    private void IgnoreEntryTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_settingIgnoreEntryFromGrid)
            return;

        _pendingKnownEntityId = null;
    }

    private void IgnoreTypeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initializing || _settingIgnoreEntryFromGrid)
            return;

        _pendingKnownEntityId = null;
    }

    private void PilotsFromGridDataGrid_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (FindAncestorOrSelf<DataGridCell>(e.OriginalSource as DependencyObject) is not { } cell)
            return;

        if (cell.DataContext is not PilotReportRow row)
            return;

        if (ReferenceEquals(cell.Column, ListFromGridPilotColumn))
        {
            if (row.CharacterId is { } characterId)
                SetIgnoreEntryFromGrid(row.Pilot, IgnoreEntryType.Pilot, characterId);
        }
        else if (ReferenceEquals(cell.Column, ListFromGridCorpColumn))
        {
            if (row.CorporationId is { } corporationId)
                SetIgnoreEntryFromGrid(row.CorporationPlain, IgnoreEntryType.Corporation, corporationId);
        }
        else if (ReferenceEquals(cell.Column, ListFromGridAllianceColumn))
        {
            if (row.AllianceId is { } allianceId)
                SetIgnoreEntryFromGrid(row.AlliancePlain, IgnoreEntryType.Alliance, allianceId);
        }
    }

    private void SetIgnoreEntryFromGrid(string name, IgnoreEntryType type, long id)
    {
        _settingIgnoreEntryFromGrid = true;
        IgnoreEntryTextBox.Text = name;
        SelectComboBoxItem(IgnoreTypeComboBox, type.ToString());
        _settingIgnoreEntryFromGrid = false;
        _pendingKnownEntityId = id;
        ShowIgnoreListMessage(string.Empty);
    }

    private async void AddIgnoreEntry_Click(object sender, RoutedEventArgs e)
    {
        var name = IgnoreEntryTextBox.Text;

        if (string.IsNullOrEmpty(name))
            return;

        var type = IgnoreTypeComboBox.SelectedItem is ComboBoxItem item
            ? Enum.Parse<IgnoreEntryType>((string)item.Tag)
            : IgnoreEntryType.Pilot;

        long id;
        string resolvedName;

        if (_pendingKnownEntityId is { } knownId)
        {
            id = knownId;
            resolvedName = name;
        }
        else
        {
            var resolved = await App.EsiClient.ResolveEntityByExactNameAsync(name, type);

            if (resolved is null)
            {
                ShowIgnoreListMessage(UiText.FormatEsiUnresolved(name, UiText.EntityTypeName(type)));
                return;
            }

            id = resolved.Id;
            resolvedName = resolved.Name;
        }

        if (_workingState.IgnoreListEntries.Any(entry => entry.Id == id && entry.Type == type))
        {
            ShowIgnoreListMessage(UiText.FormatAlreadyListed(resolvedName));
            return;
        }

        _workingState = _workingState with
        {
            IgnoreListEntries = _workingState.IgnoreListEntries
                .Append(new IgnoreListEntry { Id = id, Type = type, Name = resolvedName })
                .ToList()
        };

        IgnoreEntryTextBox.Clear();
        _pendingKnownEntityId = null;
        ShowIgnoreListMessage(string.Empty);
        RefreshIgnoreList();
    }

    private void RemoveIgnoreEntry_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: IgnoreListRow row })
            return;

        _workingState = _workingState with
        {
            IgnoreListEntries = _workingState.IgnoreListEntries
                .Where(existing => !(existing.Id == row.Id && existing.Type == row.Type))
                .ToList()
        };

        RefreshIgnoreList();
    }

    private static void SelectComboBoxItem(ComboBox comboBox, string tag)
    {
        foreach (var obj in comboBox.Items)
        {
            if (obj is ComboBoxItem item && (string)item.Tag == tag)
            {
                comboBox.SelectedItem = item;
                return;
            }
        }
    }

    private void SkipBackupOnClose_Changed(object sender, RoutedEventArgs e)
    {
        _workingSkipBackupOnClose = SkipBackupOnCloseCheckBox.IsChecked == true;

        if (_initializing || !_workingSkipBackupOnClose)
            return;

        MessageBox.Show(
            UiText.MenuWarningSkipBackupOnClose,
            UiText.MenuWarningCaption,
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
    }

    private void SaveUserDefault_Click(object sender, RoutedEventArgs e)
    {
        _workingState = _workingState with { UserDefault = UserDefaultManager.CaptureFrom(_workingState) };
        ResetMineButton.IsEnabled = true;
    }

    private void ResetMine_Click(object sender, RoutedEventArgs e)
    {
        if (_workingState.UserDefault is not { } snapshot)
            return;

        _workingState = UserDefaultManager.ApplyTo(
            _workingState,
            snapshot,
            SystemParameters.VirtualScreenLeft,
            SystemParameters.VirtualScreenTop,
            SystemParameters.VirtualScreenWidth,
            SystemParameters.VirtualScreenHeight);

        AlwaysOnTopCheckBox.IsChecked = _workingState.AlwaysOnTop;
        ShowCheckForUpdates();
        SelectComboBoxItem(ThemeComboBox, _workingState.Theme.ToString());
        SelectComboBoxItem(FontTierComboBox, _workingState.GridFontTier.ToString());
        ShowBackgroundOpacity();
        RefreshColumnsList();
        RefreshPilotSwatches();
        RefreshRelatedSwatches();
        RefreshNewPilotSwatches();
        _owner.ApplyPreviewNewPilotColor(_workingState.NewPilotColorHex);
        _owner.ApplyPreviewBounds(_workingState);
        _owner.ApplyPreviewColumns(_workingState);
    }

    private void ShowCheckForUpdates()
    {
        var wasInitializing = _initializing;
        _initializing = true;
        CheckForUpdatesCheckBox.IsChecked = _workingState.CheckForUpdates;
        _initializing = wasInitializing;
    }

    private void ResetSystem_Click(object sender, RoutedEventArgs e)
    {
        var workArea = SystemParameters.WorkArea;
        var (left, top) = WindowBoundsCalculator.CenterOn(
            workArea.Left,
            workArea.Top,
            workArea.Width,
            workArea.Height,
            UiStateDefaults.WindowWidth,
            UiStateDefaults.WindowHeight);

        _workingState = _workingState with
        {
            WindowLeft = left,
            WindowTop = top,
            WindowWidth = UiStateDefaults.WindowWidth,
            WindowHeight = UiStateDefaults.WindowHeight,
            AlwaysOnTop = UiStateDefaults.AlwaysOnTop,
            Theme = UiStateDefaults.Theme,
            GridFontTier = UiStateDefaults.DefaultGridFontTier,
            BackgroundOpacityPercent = BackgroundOpacityModel.Default,
            CheckForUpdates = UiStateDefaults.CheckForUpdates,
            Columns = UiStateDefaults.DefaultColumns,
            PilotHighlightColorHex = UiStateDefaults.PilotHighlightColorHex,
            RelatedHighlightColorHex = UiStateDefaults.RelatedHighlightColorHex,
            NewPilotColorHex = UiStateDefaults.NewPilotColorHex
        };

        AlwaysOnTopCheckBox.IsChecked = _workingState.AlwaysOnTop;
        ShowCheckForUpdates();
        SelectComboBoxItem(ThemeComboBox, _workingState.Theme.ToString());
        SelectComboBoxItem(FontTierComboBox, _workingState.GridFontTier.ToString());
        ShowBackgroundOpacity();
        RefreshColumnsList();
        RefreshPilotSwatches();
        RefreshRelatedSwatches();
        RefreshNewPilotSwatches();
        _owner.ApplyPreviewNewPilotColor(_workingState.NewPilotColorHex);
        _owner.ApplyPreviewBounds(_workingState);
        _owner.ApplyPreviewColumns(_workingState);
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        _committed = true;
        App.UiState.Commit(_workingState);
        App.SkipBackupOnClose = _workingSkipBackupOnClose;
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void ToggleDeveloperTab()
    {
        var revealing = !_workingState.DeveloperTabRevealed;
        _workingState = _workingState with { DeveloperTabRevealed = revealing };
        DeveloperTabItem.Visibility = revealing ? Visibility.Visible : Visibility.Collapsed;
        RefreshColumnsList();
        _owner.ApplyPreviewColumns(_workingState);

        if (revealing)
        {
            MessageBox.Show(
                UiText.MenuWarningDeveloperTabReveal,
                UiText.MenuWarningCaption,
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
        else if (MenuTabControl.SelectedItem == DeveloperTabItem)
        {
            MenuTabControl.SelectedIndex = 0;
        }
    }

    private void MenuTabControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initializing)
            return;

        if (!ReferenceEquals(e.OriginalSource, MenuTabControl))
            return;

        var selectedDeveloperTab = MenuTabControl.SelectedItem == DeveloperTabItem;
        var selectedIgnoreListTab = MenuTabControl.SelectedItem == IgnoreListTabItem;

        if (selectedDeveloperTab)
        {
            Width = DeveloperTabWidth;
            Height = DeveloperTabHeight;
        }
        else if (selectedIgnoreListTab)
        {
            Width = IgnoreListTabWidth;
            Height = IgnoreListTabHeight;
        }
        else
        {
            Width = DefaultWidth;
            Height = DefaultHeight;
        }

        UpdateLayout();

        if (selectedDeveloperTab)
            ForceCompositorRepaint();
    }

    private void ForceCompositorRepaint()
    {
        var previousState = WindowState;
        WindowState = WindowState.Minimized;
        WindowState = previousState;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);

        if (!_committed)
        {
            _owner.ApplyPreviewBounds(App.UiState.Current);
            AppearanceManager.ApplyTheme(App.UiState.Current.Theme);
            AppearanceManager.ApplyFontTier(App.UiState.Current.GridFontTier);
            _opacityPreview.Revert();
            _owner.ApplyPreviewColumns(App.UiState.Current);
            _owner.ApplyPreviewNewPilotColor(App.UiState.Current.NewPilotColorHex);
        }
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.Q)
        {
            e.Handled = true;
            Close();
            _owner.Close();
        }
        else if (App.DeveloperFlag.IsRevealShortcut(Keyboard.Modifiers, e.Key))
        {
            e.Handled = true;
            ToggleDeveloperTab();
        }
        else if (e.Key == Key.F1)
        {
            e.Handled = true;
            new ShortcutsWindow { Owner = this }.ShowDialog();
        }
    }
}
