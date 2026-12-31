using Killright.Shared.zKill;
using Killright.Storage.Killmails;
using Killright.Storage.Sde;
using Killright.UI.Resources;

namespace Killright.UI.ViewModels;

public static class PilotLastActivitySummaryBuilder
{
    public static PilotLastActivitySummary? Build(
        PilotRecentKillmail? lastActivity,
        ISdeReferenceDataStore? sdeStore)
    {
        if (lastActivity is null)
            return null;

        var isKill = lastActivity.ActivityType == zKillActivityType.Kill;

        return new PilotLastActivitySummary
        {
            DateTime = lastActivity.KillTimeUtc.UtcDateTime.ToString("yyyy-MM-dd HH:mm"),
            KillLoss = isKill ? UiText.LastActivityKill : UiText.LastActivityLoss,
            System = ResolveSystemName(sdeStore, lastActivity.SystemId),
            Ship = ResolveTypeName(sdeStore, lastActivity.ShipTypeId),
            Weapon = isKill ? ResolveTypeName(sdeStore, lastActivity.WeaponTypeId) : UiText.PlaceholderEmDash,
            Victim = isKill ? ResolveTypeName(sdeStore, lastActivity.VictimShipTypeId) : UiText.PlaceholderEmDash,
            Attackers = isKill ? lastActivity.AttackerCount?.ToString() ?? UiText.PlaceholderEmDash : UiText.PlaceholderEmDash,
            IsKill = isKill
        };
    }

    private static string ResolveTypeName(ISdeReferenceDataStore? sdeStore, long? typeId)
    {
        if (sdeStore is null || typeId is null)
            return UiText.PlaceholderEmDash;

        try
        {
            return sdeStore.GetTypeName(typeId.Value) ?? UiText.PlaceholderEmDash;
        }
        catch
        {
            return UiText.PlaceholderEmDash;
        }
    }

    private static string ResolveSystemName(ISdeReferenceDataStore? sdeStore, long systemId)
    {
        if (sdeStore is null)
            return UiText.PlaceholderEmDash;

        try
        {
            return sdeStore.GetSolarSystemName(systemId) ?? UiText.PlaceholderEmDash;
        }
        catch
        {
            return UiText.PlaceholderEmDash;
        }
    }
}
