using System.IO.Compression;
using System.Text;
using Killright.Core.InfoSheet;
using Killright.Integration.Sde;
using Killright.Shared.Sde;
using Killright.Shared.Time;
using Killright.Storage.Database;
using Killright.Storage.Sde;
using Killright.UI.InfoSheet;
using Killright.UI.ShipPicker;
using Killright.UI.ViewModels;
using Xunit;

namespace Killright.UI.Tests.ShipPicker;

[Collection("RealEngine")]
public sealed class ShipLossesWiringIntegrationTests : IDisposable
{
    private const long Build = 3542233;
    private const long ResolvedCharacterId = 95465499;

    private readonly string _path = Path.Combine(Path.GetTempPath(), $"shipLossesWiring.{Guid.NewGuid():N}.db");
    private readonly KillRightDatabase _database;
    private readonly SdeReferenceDataStore _store;

    public ShipLossesWiringIntegrationTests()
    {
        _database = new KillRightDatabase(new KillRightDatabaseOptions { DatabasePath = _path });
        _database.EnsureCreated();
        _store = new SdeReferenceDataStore(_database);
    }

    public void Dispose()
    {
        _database.Close();
        File.Delete(_path);
    }

    [Fact]
    public async Task ExistingDataWithoutClassification_ButtonDisabledUntilBackgroundLoad_ThenPickerOffersShipsOnly()
    {
        SeedUnclassified();
        var client = new StubClient();

        Assert.False(ButtonEnabled(ResolvedCharacterId));

        var outcome = await NewService(client).RunCheckAsync();

        Assert.Equal(SdeCheckOutcome.Replaced, outcome);
        Assert.Equal(1, client.DownloadCount);
        Assert.True(ButtonEnabled(ResolvedCharacterId));
        Assert.False(ButtonEnabled(null));

        var picker = new ShipPickerViewModel(ResolvedCharacterId, _store.GetShips());

        Assert.Equal(["Caracal", "Rifter", "Rifter Fleet Issue", "Thrasher"], picker.VisibleShips.Select(s => s.Name));
        Assert.False(picker.IsOpenEnabled);
        Assert.Null(picker.BuildLossesAddress());

        picker.FilterText = "RIF";

        Assert.Equal(["Rifter", "Rifter Fleet Issue"], picker.VisibleShips.Select(s => s.Name));

        picker.SelectedShip = picker.VisibleShips[0];

        Assert.True(picker.IsOpenEnabled);
        Assert.Equal("https://zkillboard.com/character/95465499/ship/587/losses/", picker.BuildLossesAddress());
    }

    [Fact]
    public async Task FailedLoad_LeavesButtonDisabled_AndRetrySucceedsLater()
    {
        SeedUnclassified();
        var client = new StubClient { FailDownloads = 1 };
        var service = NewService(client);

        var failed = await service.RunCheckAsync();

        Assert.Equal(SdeCheckOutcome.DownloadFailure, failed);
        Assert.False(ButtonEnabled(ResolvedCharacterId));
        Assert.Empty(_store.GetShips());

        await service.RunCheckWithRetryAsync();

        Assert.True(ButtonEnabled(ResolvedCharacterId));
    }

    [Fact]
    public async Task FirstRunWithEmptyTables_LoadsClassificationWithTheRest()
    {
        Assert.False(await _store.HasReferenceDataAsync());
        Assert.False(ButtonEnabled(ResolvedCharacterId));

        var outcome = await NewService(new StubClient()).RunCheckAsync();

        Assert.Equal(SdeCheckOutcome.Replaced, outcome);
        Assert.True(await _store.HasReferenceDataAsync());
        Assert.True(ButtonEnabled(ResolvedCharacterId));
        Assert.Equal(4, _store.GetShips().Count);
    }

    private bool ButtonEnabled(long? characterId)
    {
        var row = new PilotReportRow { CharacterId = characterId, InputName = "Pilot", Pilot = "Pilot" };
        var viewModel = new InfoSheetViewModel(
            row,
            false,
            _ => Task.FromResult<InfoSheetTotals?>(null),
            _ => Task.FromResult<DateOnly?>(null),
            _ => Task.FromResult<PilotLastActivitySummary?>(null),
            null,
            _store.HasShipClassification());

        return viewModel.IsShipLossesEnabled;
    }

    private SdeIngestionService NewService(StubClient client) =>
        new(client, _store, checkIntervalHours: 24, TimeSpan.FromMilliseconds(5), TimeSpan.FromMilliseconds(20));

    private void SeedUnclassified()
    {
        Execute("INSERT INTO main.sde_types (type_id, name) VALUES (587, 'Rifter');");
        Execute("INSERT INTO main.sde_factions (faction_id, name) VALUES (500001, 'Caldari State');");
        Execute($"UPDATE main.sde_metadata SET build_number = {Build};");
    }

    private void Execute(string sql)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static byte[] BuildZip()
    {
        using var memoryStream = new MemoryStream();

        using (var archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteEntry(
                archive,
                "types.jsonl",
                """
                {"_key": 587, "name": {"en": "Rifter"}, "published": true, "groupID": 25}
                {"_key": 11, "name": {"en": "Rifter Fleet Issue"}, "published": true, "groupID": 25}
                {"_key": 621, "name": {"en": "Caracal"}, "published": true, "groupID": 26}
                {"_key": 16227, "name": {"en": "Thrasher"}, "published": true, "groupID": 31}
                {"_key": 999, "name": {"en": "Rifter Prototype"}, "published": false, "groupID": 25}
                {"_key": 34, "name": {"en": "Tritanium"}, "published": true, "groupID": 18}
                """);
            WriteEntry(
                archive,
                "groups.jsonl",
                """
                {"_key": 25, "categoryID": 6}
                {"_key": 26, "categoryID": 6}
                {"_key": 31, "categoryID": 6}
                {"_key": 18, "categoryID": 4}
                """);
            WriteEntry(archive, "categories.jsonl", "{\"_key\": 6}\n{\"_key\": 4}");
            WriteEntry(archive, "mapSolarSystems.jsonl", """{"_key": 30000142, "name": {"en": "Jita"}}""");
            WriteEntry(archive, "npcCorporations.jsonl", """{"_key": 1000001, "deleted": false}""");
            WriteEntry(archive, "factions.jsonl", """{"_key": 500001, "name": {"en": "Caldari State"}}""");
        }

        return memoryStream.ToArray();
    }

    private static void WriteEntry(ZipArchive archive, string entryName, string contents)
    {
        var entry = archive.CreateEntry(entryName);
        using var entryStream = entry.Open();
        using var writer = new StreamWriter(entryStream, Encoding.UTF8);
        writer.Write(contents);
    }

    private sealed class StubClient : ISdeClient
    {
        public int DownloadCount { get; private set; }

        public int FailDownloads { get; set; }

        public Task<SdeManifestResult> GetManifestAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new SdeManifestResult(SdeManifestOutcome.Success, Build));

        public async Task<SdeDatasetDownloadResult> DownloadDatasetZipAsync(
            string destinationZipPath,
            IProgress<double>? progress = null,
            CancellationToken cancellationToken = default)
        {
            DownloadCount++;

            if (FailDownloads > 0)
            {
                FailDownloads--;
                return new SdeDatasetDownloadResult(SdeDatasetDownloadOutcome.Failure);
            }

            await File.WriteAllBytesAsync(destinationZipPath, BuildZip(), cancellationToken);
            return new SdeDatasetDownloadResult(SdeDatasetDownloadOutcome.Success);
        }
    }
}
