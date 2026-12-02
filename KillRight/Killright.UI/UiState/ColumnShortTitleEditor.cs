namespace Killright.UI.UiState;

public static class ColumnShortTitleEditor
{
    public static IReadOnlyList<ColumnState> SetOne(IReadOnlyList<ColumnState> columns, string columnId, bool shortTitle) =>
        columns
            .Select(column => column.Id == columnId && ColumnTitles.HasShortTitle(column.Id)
                ? column with { ShortTitle = shortTitle }
                : column)
            .ToList();

    public static IReadOnlyList<ColumnState> SetAll(IReadOnlyList<ColumnState> columns, bool shortTitle) =>
        columns
            .Select(column => ColumnTitles.HasShortTitle(column.Id) ? column with { ShortTitle = shortTitle } : column)
            .ToList();
}
