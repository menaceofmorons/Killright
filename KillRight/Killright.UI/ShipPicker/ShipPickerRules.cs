using System.Globalization;
using Killright.Shared.Sde;

namespace Killright.UI.ShipPicker;

public static class ShipNameFilter
{
    public static IReadOnlyList<SdeShip> Apply(IReadOnlyList<SdeShip> ships, string? text)
    {
        ArgumentNullException.ThrowIfNull(ships);

        var needle = text?.Trim();

        if (string.IsNullOrEmpty(needle))
            return ships;

        return ships
            .Where(ship => ship.Name.Contains(needle, StringComparison.CurrentCultureIgnoreCase))
            .ToList();
    }
}

public static class ShipLossesAddress
{
    public static string Build(long characterId, long typeId)
    {
        return string.Create(
            CultureInfo.InvariantCulture,
            $"https://zkillboard.com/character/{characterId}/ship/{typeId}/losses/");
    }
}

public static class ShipPickerOpenRule
{
    public static bool IsOpenEnabled(SdeShip? selected) => selected is not null;
}

public static class ShipLossesButtonRule
{
    public static bool IsEnabled(long? characterId, bool classificationLoaded) =>
        characterId is not null && classificationLoaded;
}
