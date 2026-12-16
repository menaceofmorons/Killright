using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using Killright.Shared.Sde;

namespace Killright.UI.ShipPicker;

public sealed class ShipPickerViewModel : INotifyPropertyChanged
{
    private readonly IReadOnlyList<SdeShip> _ships;
    private string _filterText = string.Empty;
    private IReadOnlyList<SdeShip> _visibleShips;
    private SdeShip? _selectedShip;

    public ShipPickerViewModel(long characterId, IReadOnlyList<SdeShip> ships)
    {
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
            if (!SetField(ref _filterText, value))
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
            if (!SetField(ref _visibleShips, value))
                return;

            OnPropertyChanged(nameof(NoMatchesVisibility));
        }
    }

    public SdeShip? SelectedShip
    {
        get => _selectedShip;
        set
        {
            if (!SetField(ref _selectedShip, value))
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

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;

        field = value;
        OnPropertyChanged(propertyName!);
        return true;
    }
}
