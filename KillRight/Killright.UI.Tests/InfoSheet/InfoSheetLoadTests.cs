using Killright.Core.Identity;
using Killright.Core.InfoSheet;
using Killright.Core.Sde;
using Killright.Core.zKill;
using Killright.Shared;
using Killright.Shared.Killmails;
using Killright.Shared.Sde;
using Killright.Shared.zKill;
using Killright.Storage.Database;
using Killright.Storage.Identity;
using Killright.Storage.Killmails;
using Killright.Storage.Sde;
using Killright.Storage.zKill;
using Killright.UI.InfoSheet;
using Killright.UI.ViewModels;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Killright.UI.Tests.InfoSheet;

public sealed class InfoSheetLoadTests : IDisposable
{
    private const long Pilot = 2116955190;
    private static readonly DateTimeOffset Now = new(2026, 9, 30, 12, 0, 0, TimeSpan.Zero);

    private readonly string _path = Path.Combine(Path.GetTempPath(), $"infoSheetLoad.{Guid.NewGuid():N}.db");
    private readonly KillRightDatabase _database;
    private readonly PilotIdentityCache _identities;
    private readonly zKillStatisticsCache _statistics;
    private readonly PilotLastKillmailCache _lastKillmails;
    private readonly FakeClient _client = new();

    public InfoSheetLoadTests()
    {
        _database = new KillRightDatabase(new KillRightDatabaseOptions { DatabasePath = _path });
        _database.EnsureCreated();
        _identities = new PilotIdentityCache(_database);
        _statistics = new zKillStatisticsCache(_database);
        _lastKillmails = new PilotLastKillmailCache(_database);
    }

    public void Dispose()
    {
        _database.Close();
        File.Delete(_path);
    }

    [Fact]
    public async Task Load_BirthdayTotalsAndLastActivity_ComeThroughTheCoreReader()
    {
        await _identities.UpsertRecordAsync(new PilotIdentityCacheRecord
        {
            InputName = PilotIdentityCacheRecord.NormalizeInputName("Pilot"),
            CharacterId = Pilot,
            VerifyStatus = VerifyStatus.Verified,
            Birthday = new DateOnly(2019, 4, 7),
            CachedAtUtc = Now.UtcDateTime
        });
        await _statistics.UpsertAsync(Pilot, new zKillStatistics { shipsDestroyed = 41, soloKills = 7, shipsLost = 12 }, "Gang", false);
        var reader = Reader(new SdeReferenceDataStore(_database));
        var viewModel = new InfoSheetViewModel(
            new PilotReportRow { CharacterId = Pilot, InputName = "Pilot", Pilot = "Pilot" },
            developerModeRevealed: false,
            characterId => reader.LoadTotalsAsync(characterId),
            inputName => reader.LoadBirthdayAsync(inputName),
            async characterId => PilotLastActivitySummaryBuilder.Build(
                (await reader.LoadLastActivityAsync(characterId)).Killmail,
                reader));

        await viewModel.LoadAsync();

        Assert.Equal("2019-04-07", viewModel.BirthdayValue);
        Assert.Equal("41", viewModel.TotalKillsValue);
        Assert.Equal("7", viewModel.TotalSolosValue);
        Assert.Equal("12", viewModel.TotalLossesValue);
        Assert.Equal("2026-09-27 12:00", viewModel.LastActivityDateTimeValue);
        Assert.Equal(1, reader.ZKillRequestCount);
        Assert.Equal(Now, (await _lastKillmails.GetAsync(Pilot))!.CheckedAtUtc);
    }

    [Fact]
    public void ReferenceReads_StoreUnavailable_ReportNotLoadedAndNoShipList()
    {
        var recorded = new List<string>();
        var reader = Reader(new UnreadableReference(), recorded.Add);

        Assert.False(reader.IsShipClassificationLoaded());
        Assert.Null(reader.ReadShips());
        Assert.Equal(
            ["ship classification state could not be read: unreadable", "ship list could not be read: unreadable"],
            recorded);
    }

    [Fact]
    public void Constructor_NullReference_Throws() =>
        Assert.Throws<ArgumentNullException>("reference", () => Reader(null!));

    private InfoSheetReader Reader(IReferenceDataReader reference, Action<string>? log = null) => new(
        _identities,
        _statistics,
        reference,
        _client,
        _lastKillmails,
        new RecentKillmailCache(_database, 7),
        () => Now,
        log);

    private sealed class FakeClient : IzKillClient
    {
        public long RequestCount { get; private set; }

        public Task<zKillLastKillmailResult> GetLastKillmailAsync(long characterId, CancellationToken cancellationToken = default)
        {
            RequestCount++;
            var raw = new RawKillmail(1, "hash", Now.AddDays(-3), 30001586, null, characterId, 623, false, false, []);

            return Task.FromResult(new zKillLastKillmailResult(zKillLastKillmailOutcome.Success, raw, zKillActivityType.Loss));
        }

        public Task<zKillRecentKillmailResult> GetRecentKillmailsAsync(long characterId, int pastSeconds, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<zKillStatisticsResult> GetStatisticsAsync(long characterId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    private sealed class UnreadableReference : IReferenceDataReader
    {
        public string? GetTypeName(long typeId) => null;

        public string? GetSolarSystemName(long systemId) => null;

        public string? GetFactionName(long factionId) => null;

        public bool HasShipClassification() => throw new SqliteException("unreadable", 1);

        public IReadOnlyList<SdeShip> GetShips() => throw new SqliteException("unreadable", 1);
    }
}
