using System.Windows.Input;

namespace Killright.UI.ViewModels;

public enum GridFilterClearing
{
    Nothing,
    Filters,
    FiltersAndPilotFilter
}

public sealed class GridFilter
{
    private readonly GridFilterState _state = new();
    private readonly PilotHoldState _hold;
    private readonly Func<long, bool> _isNpcCorporation;

    public GridFilter(PilotHoldState hold, Func<long, bool> isNpcCorporation)
    {
        ArgumentNullException.ThrowIfNull(hold);
        ArgumentNullException.ThrowIfNull(isNpcCorporation);

        _hold = hold;
        _isNpcCorporation = isNpcCorporation;
    }

    public bool IsPilotFilterActive => _state.IsPilotFilterActive;

    public static bool IsClearShortcut(Key key, ModifierKeys modifiers) => key == Key.R && modifiers == ModifierKeys.Control;

    public static IReadOnlyList<GridFilterField> FieldsFor(string? columnId, PilotReportRow row) =>
        Enum.GetValues<GridFilterField>()
            .Where(field => GridFilterState.ColumnIdOf(field) == columnId && GridFilterState.TryGetKey(row, field, out _))
            .ToList();

    public bool IsVisible(PilotReportRow row) => _state.IsVisible(row);

    public string HeaderPrefix(string columnId) => _state.HeaderPrefix(columnId);

    public bool Add(PilotReportRow row, GridFilterField field, GridFilterMode mode) => _state.Add(row, field, mode);

    public bool ApplyPilotFilter(PilotReportRow pilot, IEnumerable<PilotReportRow> rows)
    {
        if (!_state.ApplyPilotFilter(pilot, rows, _isNpcCorporation))
            return false;

        _hold.Hover(null);
        _hold.SetFiltered(pilot);
        return true;
    }

    public GridFilterClearing Clear()
    {
        if (!_state.IsActive)
            return GridFilterClearing.Nothing;

        var pilotFilterWasActive = _state.IsPilotFilterActive;
        _state.Clear();

        if (!pilotFilterWasActive)
            return GridFilterClearing.Filters;

        _hold.SetFiltered(null);
        return GridFilterClearing.FiltersAndPilotFilter;
    }

    public GridFilterClearing ClearForHiddenColumns(IEnumerable<string> hiddenColumnIds) =>
        hiddenColumnIds.Any(_state.CarriesFilter) ? Clear() : GridFilterClearing.Nothing;

    public bool ApplyNewScan(IReadOnlyList<PilotReportRow> rows)
    {
        _hold.Reset();

        var cleared = _state.IsActive && !_state.RetainForNewScan(rows, _isNpcCorporation);

        if (_state.PilotFilterPilot is { } filterPilot)
            _hold.SetFiltered(filterPilot);

        return cleared;
    }
}
