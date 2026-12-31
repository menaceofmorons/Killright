namespace Killright.Core.Scan;

public interface INpcCorporationReader
{
    IReadOnlySet<long> GetNpcCorporationIds();
}
