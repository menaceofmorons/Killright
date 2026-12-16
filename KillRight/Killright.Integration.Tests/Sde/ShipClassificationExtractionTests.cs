using System.IO.Compression;
using System.Text;
using Killright.Integration.Sde;
using Xunit;

namespace Killright.Integration.Tests.Sde;

public sealed class ShipClassificationExtractionTests
{
    private const string Groups = """
        {"_key": 25, "categoryID": 6}
        {"_key": 26, "categoryID": 6}
        {"_key": 18, "categoryID": 4}
        {"_key": 300}
        """;

    private const string Categories = """
        {"_key": 4}
        {"_key": 6}
        """;

    [Fact]
    public void ParseZip_PublishedTypesInShipCategory_AreMarkedAsShips()
    {
        var contents = Parse(
            """
            {"_key": 587, "name": {"en": "Rifter"}, "published": true, "groupID": 25}
            {"_key": 11567, "name": {"en": "Avatar"}, "published": true, "groupID": 26}
            """,
            Groups,
            Categories);

        Assert.All(contents.Types, type => Assert.True(type.IsShip));
        Assert.Equal(2, contents.Types.Count);
    }

    [Fact]
    public void ParseZip_TypesInOtherCategoriesOrWithoutGroup_AreNotShips()
    {
        var contents = Parse(
            """
            {"_key": 34, "name": {"en": "Tritanium"}, "published": true, "groupID": 18}
            {"_key": 35, "name": {"en": "No Category Group"}, "published": true, "groupID": 300}
            {"_key": 36, "name": {"en": "Unknown Group"}, "published": true, "groupID": 9999}
            {"_key": 37, "name": {"en": "No Group"}, "published": true}
            {"_key": 587, "name": {"en": "Rifter"}, "published": true, "groupID": 25}
            """,
            Groups,
            Categories);

        Assert.Equal(5, contents.Types.Count);
        Assert.Equal(587, Assert.Single(contents.Types, type => type.IsShip).TypeId);
    }

    [Fact]
    public void ParseZip_UnpublishedShipType_IsExcluded()
    {
        var contents = Parse(
            """
            {"_key": 588, "name": {"en": "Hidden Ship"}, "published": false, "groupID": 25}
            {"_key": 587, "name": {"en": "Rifter"}, "published": true, "groupID": 25}
            """,
            Groups,
            Categories);

        Assert.Equal(587, Assert.Single(contents.Types).TypeId);
    }

    [Fact]
    public void ParseZip_ShipCategoryAbsent_Throws()
    {
        Assert.Throws<InvalidDataException>(() => Parse(
            """{"_key": 587, "name": {"en": "Rifter"}, "published": true, "groupID": 25}""",
            Groups,
            """{"_key": 4}"""));
    }

    [Fact]
    public void ParseZip_NoGroupInShipCategory_Throws()
    {
        Assert.Throws<InvalidDataException>(() => Parse(
            """{"_key": 34, "name": {"en": "Tritanium"}, "published": true, "groupID": 18}""",
            """{"_key": 18, "categoryID": 4}""",
            Categories));
    }

    [Fact]
    public void ParseZip_NoPublishedShipType_Throws()
    {
        Assert.Throws<InvalidDataException>(() => Parse(
            """{"_key": 588, "name": {"en": "Hidden Ship"}, "published": false, "groupID": 25}""",
            Groups,
            Categories));
    }

    [Theory]
    [InlineData("groups.jsonl")]
    [InlineData("categories.jsonl")]
    public void ParseZip_MissingGroupOrCategoryEntry_Throws(string omittedEntry)
    {
        var zipPath = WriteZip(string.Empty, Groups, Categories, omittedEntry);

        try
        {
            var exception = Assert.Throws<InvalidDataException>(() => SdeDatasetParser.ParseZip(zipPath));

            Assert.Contains(omittedEntry, exception.Message);
        }
        finally
        {
            File.Delete(zipPath);
        }
    }

    private static Killright.Shared.Sde.SdeDatasetContents Parse(string types, string groups, string categories)
    {
        var zipPath = WriteZip(types, groups, categories, omittedEntry: null);

        try
        {
            return SdeDatasetParser.ParseZip(zipPath);
        }
        finally
        {
            File.Delete(zipPath);
        }
    }

    private static string WriteZip(string types, string groups, string categories, string? omittedEntry)
    {
        var zipPath = Path.Combine(Path.GetTempPath(), $"sde-ship-{Guid.NewGuid():N}.zip");

        using var stream = File.Create(zipPath);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Create);

        var entries = new Dictionary<string, string>
        {
            ["types.jsonl"] = types,
            ["groups.jsonl"] = groups,
            ["categories.jsonl"] = categories,
            ["mapSolarSystems.jsonl"] = string.Empty,
            ["npcCorporations.jsonl"] = string.Empty,
            ["factions.jsonl"] = string.Empty,
        };

        foreach (var (name, contents) in entries)
        {
            if (name == omittedEntry)
                continue;

            using var entryStream = archive.CreateEntry(name).Open();
            using var writer = new StreamWriter(entryStream, Encoding.UTF8);
            writer.Write(contents);
        }

        return zipPath;
    }
}
