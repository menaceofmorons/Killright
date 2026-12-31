using System.Data.Common;
using Killright.Core.Killmails;
using Killright.Core.Sde;
using Killright.Shared.zKill;
using Killright.UI.Resources;

namespace Killright.UI.ViewModels;

public static class PilotLastActivitySummaryBuilder
{
    public static PilotLastActivitySummary? Build(
        PilotRecentKillmail? lastActivity,
        IReferenceNameReader? referenceNames,
        Action<string>? log = null)
    {
        if (lastActivity is null)
            return null;

        var isKill = lastActivity.ActivityType == zKillActivityType.Kill;

        return new PilotLastActivitySummary
        {
            DateTime = lastActivity.KillTimeUtc.UtcDateTime.ToString("yyyy-MM-dd HH:mm"),
            KillLoss = isKill ? UiText.LastActivityKill : UiText.LastActivityLoss,
            System = ResolveSystemName(referenceNames, lastActivity.SystemId, log),
            Ship = ResolveTypeName(referenceNames, lastActivity.ShipTypeId, log),
            Weapon = isKill ? ResolveTypeName(referenceNames, lastActivity.WeaponTypeId, log) : UiText.PlaceholderEmDash,
            Victim = isKill ? ResolveTypeName(referenceNames, lastActivity.VictimShipTypeId, log) : UiText.PlaceholderEmDash,
            Attackers = isKill ? lastActivity.AttackerCount?.ToString() ?? UiText.PlaceholderEmDash : UiText.PlaceholderEmDash,
            IsKill = isKill
        };
    }

    private static string ResolveTypeName(IReferenceNameReader? referenceNames, long? typeId, Action<string>? log)
    {
        if (referenceNames is null || typeId is null)
            return UiText.PlaceholderEmDash;

        try
        {
            return referenceNames.GetTypeName(typeId.Value) ?? UiText.PlaceholderEmDash;
        }
        catch (DbException exception)
        {
            log?.Invoke($"type name {typeId} could not be read: {exception.Message}");
            return UiText.PlaceholderEmDash;
        }
    }

    private static string ResolveSystemName(IReferenceNameReader? referenceNames, long systemId, Action<string>? log)
    {
        if (referenceNames is null)
            return UiText.PlaceholderEmDash;

        try
        {
            return referenceNames.GetSolarSystemName(systemId) ?? UiText.PlaceholderEmDash;
        }
        catch (DbException exception)
        {
            log?.Invoke($"solar system name {systemId} could not be read: {exception.Message}");
            return UiText.PlaceholderEmDash;
        }
    }
}
