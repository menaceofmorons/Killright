using Killright.Core.Scan;
using Killright.UI.Resources;
using Killright.Core.Engine;

namespace Killright.UI.ViewModels;

public static class PilotGroupCountAnnotator
{
    public static void Annotate(IReadOnlyList<PilotReportRow> rows, IReadOnlyList<SameGroupCounts> counts)
    {
        for (var index = 0; index < rows.Count; index++)
            AnnotateSameGroups(rows[index], counts[index]);

        AnnotateGroupCell(rows);
    }

    private static void AnnotateSameGroups(PilotReportRow row, SameGroupCounts counts)
    {
        if (counts.Alliance >= 2)
            row.Alliance = UiText.FormatNameWithGroupCount(row.Alliance, counts.Alliance);

        if (counts.Corporation >= 2)
            row.Corporation = UiText.FormatNameWithGroupCount(row.Corporation, counts.Corporation);

        row.FactionWarfare = PilotReportRowFactory.FormatFactionWarfare(row.FactionId, counts.Faction);
    }

    private static void AnnotateGroupCell(IReadOnlyList<PilotReportRow> rows)
    {
        foreach (var row in rows)
        {
            var directCount = row.GroupRelationships.Count(relationship => relationship.LinkType == RelationshipLinkType.Direct);
            var chainCount = row.GroupRelationships.Count(relationship => relationship.LinkType == RelationshipLinkType.Chain);

            row.Group = UiText.FormatSlashPair(FormatGroupCount(directCount), FormatGroupCount(chainCount));
        }
    }

    private static string FormatGroupCount(int count) => count == 0 ? UiText.PlaceholderDash : count.ToString();
}
