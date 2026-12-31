namespace Killright.Core.Identity;

public static class EsiEntityTypes
{
    public const string Corporation = "C";
    public const string Alliance = "A";
}

public sealed record EsiEntityName(long EntityId, string EntityType, string Name);
