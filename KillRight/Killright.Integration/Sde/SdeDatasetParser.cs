using System.IO.Compression;
using System.Text.Json;
using Killright.Shared.Sde;

namespace Killright.Integration.Sde;

public static class SdeDatasetParser
{
    private const string TypesEntryName = "types.jsonl";
    private const string SolarSystemsEntryName = "mapSolarSystems.jsonl";
    private const string NpcCorporationsEntryName = "npcCorporations.jsonl";
    private const string FactionsEntryName = "factions.jsonl";
    private const string GroupsEntryName = "groups.jsonl";
    private const string CategoriesEntryName = "categories.jsonl";
    private const long ShipCategoryId = 6;

    public static SdeDatasetContents ParseZip(string zipPath)
    {
        using var archive = ZipFile.OpenRead(zipPath);

        var shipGroupIds = ParseShipGroupIds(
            RequireEntry(archive, GroupsEntryName),
            RequireEntry(archive, CategoriesEntryName));
        if (shipGroupIds.Count == 0)
            throw new InvalidDataException($"SDE dataset has no group in ship category {ShipCategoryId}.");

        var types = ParseTypes(RequireEntry(archive, TypesEntryName), shipGroupIds);

        if (!types.Exists(type => type.IsShip))
            throw new InvalidDataException("SDE dataset has no published ship type.");

        var solarSystems = ParseSolarSystems(RequireEntry(archive, SolarSystemsEntryName));
        var npcCorporationIds = ParseNpcCorporationIds(RequireEntry(archive, NpcCorporationsEntryName));
        var factions = ParseFactions(RequireEntry(archive, FactionsEntryName));

        return new SdeDatasetContents(types, solarSystems, npcCorporationIds, factions);
    }

    private static ZipArchiveEntry RequireEntry(ZipArchive archive, string entryName)
    {
        return archive.GetEntry(entryName)
            ?? throw new InvalidDataException($"SDE dataset zip is missing required entry '{entryName}'.");
    }

    private static List<SdeType> ParseTypes(ZipArchiveEntry entry, IReadOnlySet<long> shipGroupIds)
    {
        var types = new List<SdeType>();

        foreach (var line in ReadJsonLines(entry))
        {
            if (!line.RootElement.TryGetProperty("published", out var publishedProperty)
                || publishedProperty.ValueKind != JsonValueKind.True)
                continue;

            if (!TryGetKeyAndEnglishName(line.RootElement, out var typeId, out var name))
                continue;

            var isShip = line.RootElement.TryGetProperty("groupID", out var groupProperty)
                && groupProperty.ValueKind == JsonValueKind.Number
                && shipGroupIds.Contains(groupProperty.GetInt64());

            types.Add(new SdeType(typeId, name, isShip));
        }

        return types;
    }

    private static HashSet<long> ParseShipGroupIds(ZipArchiveEntry groupsEntry, ZipArchiveEntry categoriesEntry)
    {
        var shipCategoryPresent = false;

        foreach (var line in ReadJsonLines(categoriesEntry))
        {
            if (line.RootElement.TryGetProperty("_key", out var keyProperty)
                && keyProperty.ValueKind == JsonValueKind.Number
                && keyProperty.GetInt64() == ShipCategoryId)
                shipCategoryPresent = true;
        }

        var groupIds = new HashSet<long>();

        if (!shipCategoryPresent)
            return groupIds;

        foreach (var line in ReadJsonLines(groupsEntry))
        {
            if (line.RootElement.TryGetProperty("_key", out var keyProperty)
                && keyProperty.ValueKind == JsonValueKind.Number
                && line.RootElement.TryGetProperty("categoryID", out var categoryProperty)
                && categoryProperty.ValueKind == JsonValueKind.Number
                && categoryProperty.GetInt64() == ShipCategoryId)
                groupIds.Add(keyProperty.GetInt64());
        }

        return groupIds;
    }

    private static List<SdeSolarSystem> ParseSolarSystems(ZipArchiveEntry entry)
    {
        var solarSystems = new List<SdeSolarSystem>();

        foreach (var line in ReadJsonLines(entry))
        {
            if (!TryGetKeyAndEnglishName(line.RootElement, out var systemId, out var name))
                continue;

            solarSystems.Add(new SdeSolarSystem(systemId, name));
        }

        return solarSystems;
    }

    private static List<SdeFaction> ParseFactions(ZipArchiveEntry entry)
    {
        var factions = new List<SdeFaction>();

        foreach (var line in ReadJsonLines(entry))
        {
            if (!TryGetKeyAndEnglishName(line.RootElement, out var factionId, out var name))
                continue;

            factions.Add(new SdeFaction(factionId, name));
        }

        return factions;
    }

    private static List<long> ParseNpcCorporationIds(ZipArchiveEntry entry)
    {
        var corporationIds = new List<long>();

        foreach (var line in ReadJsonLines(entry))
        {
            if (!line.RootElement.TryGetProperty("_key", out var keyProperty))
                continue;

            corporationIds.Add(keyProperty.GetInt64());
        }

        return corporationIds;
    }

    private static bool TryGetKeyAndEnglishName(JsonElement root, out long key, out string name)
    {
        key = 0;
        name = string.Empty;

        if (!root.TryGetProperty("_key", out var keyProperty))
            return false;

        if (!root.TryGetProperty("name", out var nameProperty)
            || nameProperty.ValueKind != JsonValueKind.Object
            || !nameProperty.TryGetProperty("en", out var englishNameProperty)
            || englishNameProperty.ValueKind != JsonValueKind.String)
            return false;

        var englishName = englishNameProperty.GetString();

        if (string.IsNullOrEmpty(englishName))
            return false;

        key = keyProperty.GetInt64();
        name = englishName;
        return true;
    }

    private static IEnumerable<JsonDocument> ReadJsonLines(ZipArchiveEntry entry)
    {
        using var stream = entry.Open();
        using var reader = new StreamReader(stream);

        string? line;

        while ((line = reader.ReadLine()) is not null)
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            JsonDocument document;

            try
            {
                document = JsonDocument.Parse(line);
            }
            catch (JsonException)
            {
                continue;
            }

            using (document)
            {
                yield return document;
            }
        }
    }
}
