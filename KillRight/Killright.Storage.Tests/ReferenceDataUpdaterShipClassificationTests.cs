using System.IO.Compression;
using System.Text;
using Killright.Integration.Sde;
using Killright.Shared.Sde;
using Killright.Shared.Time;
using Killright.Storage.Database;
using Killright.Storage.Sde;
using Xunit;

namespace Killright.Storage.Tests;

public sealed class ReferenceDataUpdaterShipClassificationTests
{
    private const long Build = 3542233;

    [Fact]
    public async Task SameBuildWithClassification_RecordsCheckOnly()
    {
        var store = CreateStore();
        await SeedAsync(store, isShip: true);
        var client = new StubClient(Build);

        var outcome = await NewService(client, store).RunCheckAsync();

        Assert.Equal(SdeCheckOutcome.UpToDate, outcome);
        Assert.Equal(0, client.DownloadCount);
    }

    [Fact]
    public async Task SameBuildWithoutClassification_DownloadsOnceWithoutFirstRunPath_ThenRecordsCheckOnly()
    {
        var store = CreateStore();
        await SeedAsync(store, isShip: false);
        await store.RecordCheckAsync(ApplicationClock.UtcNow, "UpToDate", succeeded: true);
        var client = new StubClient(Build);

        Assert.True(await store.HasReferenceDataAsync());
        Assert.False(store.HasShipClassification());

        var first = await NewService(client, store).RunCheckAsync();

        Assert.Equal(SdeCheckOutcome.Replaced, first);
        Assert.Equal(1, client.DownloadCount);
        Assert.True(store.HasShipClassification());
        Assert.Single(store.GetShips());

        var second = await NewService(client, store).RunCheckAsync();

        Assert.Equal(SdeCheckOutcome.Skipped, second);
        Assert.Equal(1, client.DownloadCount);
    }

    [Fact]
    public async Task LaterStartOnSameBuildWithClassification_RecordsCheckOnly()
    {
        var store = CreateStore();
        await SeedAsync(store, isShip: false);
        var client = new StubClient(Build);

        await NewService(client, store).RunCheckAsync();
        await store.RecordCheckAsync(ApplicationClock.UtcNow.AddDays(-2), "UpToDate", succeeded: true);

        var outcome = await NewService(client, store).RunCheckAsync();

        Assert.Equal(SdeCheckOutcome.UpToDate, outcome);
        Assert.Equal(1, client.DownloadCount);
    }

    [Fact]
    public async Task EmptyTables_UseFirstRunPathAndLoadClassificationWithTheRest()
    {
        var store = CreateStore();
        var client = new StubClient(Build);

        Assert.False(await store.HasReferenceDataAsync());

        var outcome = await NewService(client, store).RunCheckAsync();

        Assert.Equal(SdeCheckOutcome.Replaced, outcome);
        Assert.True(await store.HasReferenceDataAsync());
        Assert.True(store.HasShipClassification());
        Assert.Equal("Caldari State", store.GetFactionName(500001));
    }

    [Fact]
    public async Task FailedLoad_LeavesTablesUntouched_RecordsNoSuccessfulCheck_AndIsRetried()
    {
        var store = CreateStore();
        await SeedAsync(store, isShip: false);
        var client = new StubClient(Build) { FailDownloads = 1 };
        var service = NewService(client, store);

        var failed = await service.RunCheckAsync();

        Assert.Equal(SdeCheckOutcome.DownloadFailure, failed);
        Assert.False(store.HasShipClassification());
        Assert.Equal("Rifter", store.GetTypeName(587));
        var metadata = await store.GetMetadataAsync();
        Assert.Equal("DownloadFailure", metadata.LastCheckResult);
        Assert.Null(metadata.LastCheckedUtc);

        await service.RunCheckWithRetryAsync();

        Assert.Equal(2, client.DownloadCount);
        Assert.True(store.HasShipClassification());
    }

    [Fact]
    public async Task BackgroundLoad_DoesNotBlockCaller_AndStoredDataStaysReadable()
    {
        var store = CreateStore();
        await SeedAsync(store, isShip: false);
        var gate = new TaskCompletionSource();
        var client = new StubClient(Build) { DownloadGate = gate.Task };

        var running = Task.Run(() => NewService(client, store).RunCheckWithRetryAsync());

        await client.DownloadStarted.Task.WaitAsync(TimeSpan.FromSeconds(30));

        Assert.False(running.IsCompleted);
        Assert.Equal("Rifter", store.GetTypeName(587));

        gate.SetResult();
        await running.WaitAsync(TimeSpan.FromSeconds(30));

        Assert.True(store.HasShipClassification());
    }

    private static SdeIngestionService NewService(StubClient client, SdeReferenceDataStore store) =>
        new(client, store, checkIntervalHours: 24, TimeSpan.FromMilliseconds(5), TimeSpan.FromMilliseconds(20));

    private async Task SeedAsync(SdeReferenceDataStore store, bool isShip)
    {
        if (isShip)
        {
            await store.ReplaceTablesAsync(new SdeReplacementData(
                Types: [new SdeType(587, "Rifter", IsShip: true)],
                SolarSystems: [],
                NpcCorporationIds: [],
                BuildNumber: Build,
                UpdatedUtc: ApplicationClock.UtcNow.AddDays(-3),
                Factions: [new SdeFaction(500001, "Caldari State")]));
            return;
        }

        Execute("INSERT INTO main.sde_types (type_id, name) VALUES (587, 'Rifter');");
        Execute("INSERT INTO main.sde_factions (faction_id, name) VALUES (500001, 'Caldari State');");
        Execute($"UPDATE main.sde_metadata SET build_number = {Build};");
    }

    private KillRightDatabase _database = null!;

    private SdeReferenceDataStore CreateStore()
    {
        var path = Path.Combine(Path.GetTempPath(), $"sdeShipUpdater.{Guid.NewGuid():N}.db");
        _database = new KillRightDatabase(new KillRightDatabaseOptions { DatabasePath = path });
        _database.EnsureCreated();
        return new SdeReferenceDataStore(_database);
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
            WriteEntry(archive, "types.jsonl", """{"_key": 587, "name": {"en": "Rifter"}, "published": true, "groupID": 25}""");
            WriteEntry(archive, "groups.jsonl", """{"_key": 25, "categoryID": 6}""");
            WriteEntry(archive, "categories.jsonl", """{"_key": 6}""");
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
        private readonly long _build;

        public StubClient(long build) => _build = build;

        public int DownloadCount { get; private set; }

        public int FailDownloads { get; set; }

        public Task? DownloadGate { get; set; }

        public TaskCompletionSource DownloadStarted { get; } = new();

        public Task<SdeManifestResult> GetManifestAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new SdeManifestResult(SdeManifestOutcome.Success, _build));

        public async Task<SdeDatasetDownloadResult> DownloadDatasetZipAsync(
            string destinationZipPath,
            IProgress<double>? progress = null,
            CancellationToken cancellationToken = default)
        {
            DownloadCount++;
            DownloadStarted.TrySetResult();

            if (DownloadGate is not null)
                await DownloadGate;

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
