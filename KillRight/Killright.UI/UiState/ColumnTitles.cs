using Killright.UI.Resources;

namespace Killright.UI.UiState;

public static class ColumnTitles
{
    public static bool HasShortTitle(string columnId) => ShortTitleOrNull(columnId) is not null;

    public static string FullTitle(string columnId) => columnId switch
    {
        ColumnIds.Threat => UiText.ColumnsLabelThreat,
        ColumnIds.Pilot => UiText.ColumnsLabelPilot,
        ColumnIds.Relationship => UiText.ColumnsLabelRelationship,
        ColumnIds.Style => UiText.ColumnsLabelStyle,
        ColumnIds.SecurityStatus => UiText.ColumnsLabelSec,
        ColumnIds.Week => UiText.ColumnsLabelWeek,
        ColumnIds.Group => UiText.ColumnsLabelGroup,
        ColumnIds.Corporation => UiText.ColumnsLabelCorporation,
        ColumnIds.Alliance => UiText.ColumnsLabelAlliance,
        ColumnIds.FactionWarfare => UiText.ColumnsLabelFactionWarfare,
        ColumnIds.LastActive => UiText.ColumnsLabelLastKill,
        ColumnIds.Notes => UiText.ColumnsLabelNotes,
        ColumnIds.Verify => UiText.ColumnsLabelVerify,
        _ => string.Empty
    };

    public static string ShortTitle(string columnId) => ShortTitleOrNull(columnId) ?? FullTitle(columnId);

    public static bool IsShown(string columnId, bool shortTitle) => shortTitle && HasShortTitle(columnId);

    public static string Header(string columnId, bool shortTitle, string filterMarker) =>
        filterMarker + (IsShown(columnId, shortTitle) ? ShortTitle(columnId) : FullTitle(columnId));

    public static string? Tooltip(string columnId, bool shortTitle) =>
        IsShown(columnId, shortTitle) ? FullTitle(columnId) : null;

    private static string? ShortTitleOrNull(string columnId) => columnId switch
    {
        ColumnIds.Threat => UiText.GridColumnTitleShortThreat,
        ColumnIds.Pilot => UiText.GridColumnTitleShortPilot,
        ColumnIds.Relationship => UiText.GridColumnTitleShortRelationship,
        ColumnIds.Style => UiText.GridColumnTitleShortStyle,
        ColumnIds.SecurityStatus => UiText.GridColumnTitleShortSec,
        ColumnIds.Week => UiText.GridColumnTitleShortWeek,
        ColumnIds.Group => UiText.GridColumnTitleShortGroup,
        ColumnIds.Corporation => UiText.GridColumnTitleShortCorporation,
        ColumnIds.Alliance => UiText.GridColumnTitleShortAlliance,
        ColumnIds.FactionWarfare => UiText.GridColumnTitleShortFactionWarfare,
        ColumnIds.LastActive => UiText.GridColumnTitleShortLastKill,
        ColumnIds.Notes => UiText.GridColumnTitleShortNotes,
        _ => null
    };
}
