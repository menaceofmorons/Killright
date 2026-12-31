using Killright.Shared;

namespace Killright.Core.Scan;

public sealed record IgnoreListEntry
{
    public long Id { get; init; }

    public IgnoreEntryType Type { get; init; }

    public string Name { get; init; } = string.Empty;
}
