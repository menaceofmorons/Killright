using System.IO;
using Killright.UI.UiState;
using Xunit;

namespace Killright.UI.Tests.UiState;

public sealed class ShortColumnTitleTests
{
    public static TheoryData<string, string, string> Titles => new()
    {
        { ColumnIds.Threat, "Threat", "T" },
        { ColumnIds.Pilot, "Pilot", "P" },
        { ColumnIds.Relationship, "Relationship", "R" },
        { ColumnIds.Style, "Style", "St" },
        { ColumnIds.SecurityStatus, "Sec", "Sc" },
        { ColumnIds.Week, "Week", "W" },
        { ColumnIds.Group, "Group", "G" },
        { ColumnIds.Corporation, "Corporation", "C" },
        { ColumnIds.Alliance, "Alliance", "A" },
        { ColumnIds.FactionWarfare, "FW", "F" },
        { ColumnIds.LastActive, "Last Kill", "L" },
        { ColumnIds.Notes, "Notes", "N" }
    };

    [Theory]
    [MemberData(nameof(Titles))]
    public void FullAndShortTitles_ComeFromTheResourceSet(string columnId, string full, string shortTitle)
    {
        Assert.Equal(full, ColumnTitles.FullTitle(columnId));
        Assert.Equal(shortTitle, ColumnTitles.ShortTitle(columnId));
        Assert.True(ColumnTitles.HasShortTitle(columnId));
    }

    [Theory]
    [MemberData(nameof(Titles))]
    public void Header_ShowsShortOrFullTitle(string columnId, string full, string shortTitle)
    {
        Assert.Equal(full, ColumnTitles.Header(columnId, false, string.Empty));
        Assert.Equal(shortTitle, ColumnTitles.Header(columnId, true, string.Empty));
    }

    [Fact]
    public void DefaultWidths_FitTheFullThreatAndRelationshipTitles()
    {
        var widths = UiStateDefaults.DefaultColumns.ToDictionary(column => column.Id, column => column.Width);

        Assert.True(widths[ColumnIds.Threat] >= 70);
        Assert.True(widths[ColumnIds.Relationship] >= 100);
    }

    [Fact]
    public void FilterMarker_PrecedesTheShortTitle()
    {
        Assert.Equal("(F) St", ColumnTitles.Header(ColumnIds.Style, true, "(F) "));
        Assert.Equal("(I) Style", ColumnTitles.Header(ColumnIds.Style, false, "(I) "));
    }

    [Theory]
    [MemberData(nameof(Titles))]
    public void Tooltip_IsFullTitleOnlyWhileShort(string columnId, string full, string _)
    {
        Assert.Equal(full, ColumnTitles.Tooltip(columnId, true));
        Assert.Null(ColumnTitles.Tooltip(columnId, false));
    }

    [Fact]
    public void UnknownColumn_HasNoShortTitle()
    {
        Assert.False(ColumnTitles.HasShortTitle("RemovedColumn"));
        Assert.Equal(string.Empty, ColumnTitles.Header("RemovedColumn", true, string.Empty));
        Assert.Null(ColumnTitles.Tooltip("RemovedColumn", true));
    }

    [Fact]
    public void DefaultColumns_AreAllFull()
    {
        Assert.All(UiStateDefaults.DefaultColumns, column => Assert.False(column.ShortTitle));
    }

    [Fact]
    public void ShortTitleChoice_RoundTripsKeyedByColumnId()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");

        try
        {
            var columns = UiStateDefaults.DefaultColumns
                .Select(column => column.Id == ColumnIds.Corporation ? column with { ShortTitle = true } : column)
                .ToList();

            UiStateLoader.Save(new UiStateModel { Columns = columns }, path);
            var loaded = UiStateLoader.LoadOrDefault(path).State;
            var reconciled = UiStateDefaults.ReconcileColumns(loaded.Columns);

            Assert.Equal(new[] { ColumnIds.Corporation }, reconciled.Where(column => column.ShortTitle).Select(column => column.Id));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void FileWithoutShortTitleField_LoadsAllFull()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");

        try
        {
            File.WriteAllText(path, "{\"version\":2,\"columns\":[{\"id\":\"Pilot\",\"displayIndex\":0,\"width\":170,\"visible\":true},{\"id\":\"Threat\",\"displayIndex\":1,\"width\":50,\"visible\":true}]}");

            var loaded = UiStateLoader.LoadOrDefault(path);

            Assert.False(loaded.WasCorrupt);
            Assert.All(UiStateDefaults.ReconcileColumns(loaded.State.Columns), column => Assert.False(column.ShortTitle));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
