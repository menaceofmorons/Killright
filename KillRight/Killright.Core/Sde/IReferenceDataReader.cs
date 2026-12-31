using Killright.Shared.Sde;

namespace Killright.Core.Sde;

public interface IReferenceNameReader
{
    string? GetTypeName(long typeId);

    string? GetSolarSystemName(long systemId);
}

public interface IReferenceDataReader : IReferenceNameReader
{
    string? GetFactionName(long factionId);

    bool HasShipClassification();

    IReadOnlyList<SdeShip> GetShips();
}
