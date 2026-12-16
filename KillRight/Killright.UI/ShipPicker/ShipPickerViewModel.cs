using System.ComponentModel;
using System.Windows;
using Killright.Shared.Sde;
using Killright.UI.ViewModels;

namespace Killright.UI.ShipPicker;

public sealed class ShipPickerViewModel : INotifyPropertyChanged
{
    private readonly IReadOnlyList<SdeShip> _ships;
    private string _filterText = string.Empty;
    private IReadOnlyList<SdeShip> _visibleShips;
    private SdeShip? _selectedShip;

    public ShipPickerViewModel(long characterId, IReadOnlyList<SdeShip> ships)
    {
        ArgumentNullException.ThrowIfNull(ships);

        CharacterId = characterId;
        _ships = ships;
        _visibleShips = ships;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public long CharacterId { get; }

    public string FilterText
    {
        get => _filterText;
        set
        {
            if (!PropertyChangeNotifier.SetField(this, PropertyChanged, ref _filterText, value))
                return;

            VisibleShips = ShipNameFilter.Apply(_ships, value);
            OnPropertyChanged(nameof(FilterHintVisibility));

            if (_selectedShip is not null && !_visibleShips.Contains(_selectedShip))
                SelectedShip = null;
        }
    }

    public IReadOnlyList<SdeShip> VisibleShips
    {
        get => _visibleShips;
        private set
        {
            if (!PropertyChangeNotifier.SetField(this, PropertyChanged, ref _visibleShips, value))
                return;

            OnPropertyChanged(nameof(NoMatchesVisibility));
        }
    }

    public SdeShip? SelectedShip
    {
        get => _selectedShip;
        set
        {
            if (!PropertyChangeNotifier.SetField(this, PropertyChanged, ref _selectedShip, value))
                return;

            OnPropertyChanged(nameof(IsOpenEnabled));
        }
    }

    public bool IsOpenEnabled => ShipPickerOpenRule.IsOpenEnabled(_selectedShip);

    public Visibility NoMatchesVisibility => _visibleShips.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

    public Visibility FilterHintVisibility => _filterText.Length == 0 ? Visibility.Visible : Visibility.Collapsed;

    public string? BuildLossesAddress() =>
        _selectedShip is null ? null : ShipLossesAddress.Build(CharacterId, _selectedShip.TypeId);

    private void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
