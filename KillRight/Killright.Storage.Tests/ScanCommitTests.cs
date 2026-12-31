using Microsoft.Data.Sqlite;
using Killright.Core.Engine;
using Killright.Core.Esi;
using Killright.Core.Models;
using Killright.Core.RateLimiting;
using Killright.Core.Scan;
using Killright.Core.zKill;
using Killright.Shared;
using Killright.Shared.Diagnostics;
using Killright.Shared.Killmails;
using Killright.Shared.Time;
using Killright.Shared.zKill;
using Killright.Storage.Database;
using Killright.Storage.Identity;
using Killright.Storage.Scan;
using Killright.Storage.Sde;
using Killright.Storage.zKill;
using Xunit;

namespace Killright.Storage.Tests;

public sealed class ScanCommitTests : IDisposable
{
    private const long Lukas = 95465499;
    private const long Tral = 91321792;
    private const int Threshold = 11;
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(ApplicationClock.UtcNow.ToUnixTimeSeconds());

    private readonly string _path = Path.Combine(Path.GetTempPath(), $"scanCommit.{Guid.NewGuid():N}.db");
    private readonly KillRightDatabase _database;

    public ScanCommitTests()
    {
        _database = new KillRightDatabase(new KillRightDatabaseOptions { DatabasePath = _path });
        _database.EnsureCreated();
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();

        foreach (var suffix in new[] { string.Empty, "-wal", "-shm" })
            File.Delete(_path + suffix);
    }

    [Fact]
    public void Commit_FailingOnTheLastTable_KeepsNothingOfTheBatch()
    {
        Execute("CREATE TRIGGER fail_activity BEFORE INSERT ON zkill_activity_cache BEGIN SELECT RAISE(ABORT, 'refused'); END;");
        IScanStore store = new ScanStore(_database);
        var batch = new ScanWriteBatch();
        batch.AddStatistics(new PendingStatistics(Lukas, new zKillStatistics(), "Gang", false, Now));
        batch.AddKillmails(0, Lukas, [Killmail(1, 30000142, Lukas)]);
        batch.AddActivity(Activity(Now, Now));

        using (var session = store.OpenScanSession())
            Assert.Throws<SqliteException>(() => store.Commit(session, batch, Threshold, Now));

        Assert.Equal(0, Count("zkill_statistics_cache"));
        Assert.Equal(0, Count("zkill_killmails"));
        Assert.Equal(0, Count("zkill_killmail_attackers"));
    }

    [Theory]
    [InlineData("recent", 0, 0)]
    [InlineData("grid", 1, 0)]
    [InlineData(null, 1, 1)]
    public async Task Scan_CancelledAtAPoint_KeepsOnlyTheCommitsMadeBeforeIt(string? cancelAt, int killmails, int engineActivities)
    {
        using var cancellation = new CancellationTokenSource();

        void Reach(string point)
        {
            if (point == cancelAt)
                cancellation.Cancel();
        }

        var pipeline = Pipeline(Reach);

        var scan = pipeline.RunAsync(["Lukas Naarii"], null, new ScanContext(1, cancellation.Token, () => true));

        if (cancelAt is null)
            await scan;
        else
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => scan);

        Assert.Equal(killmails, Count("zkill_killmails"));
        Assert.Equal(killmails, Count("pilot_identity_cache"));
        var activity = await new zKillActivityCache(_database).GetAsync(Lukas);
        Assert.Equal(engineActivities, activity?.KillsWeek == FakeRuntime.WeekKills ? 1 : 0);
    }

    [Fact]
    public void Commit_KnownKillmail_IsNotRewrittenAndAPilotScannedLaterIsStillLinked()
    {
        var store = new ScanStore(_database);
        var first = new ScanWriteBatch();
        first.AddKillmails(0, Lukas, [Killmail(1, 30000142, Lukas, Tral)]);
        var later = new ScanWriteBatch();
        later.AddKillmails(0, Tral, [Killmail(1, 30000999, Lukas, Tral)]);

        using (var session = store.OpenScanSession())
        {
            store.Commit(session, first, 1, Now);
            Assert.Equal(1, Count("zkill_killmail_attackers"));
            store.Commit(session, later, 1, Now);
        }

        Assert.Equal(1, Count("zkill_killmails"));
        Assert.Equal(2, Count("zkill_killmail_attackers"));
        Assert.Equal(30000142, Scalar("SELECT system_id FROM zkill_killmails;"));
    }

    [Theory]
    [InlineData(-10, -1)]
    [InlineData(-1, -1)]
    public async Task Commit_ActivityResolvedFromOlderOrEqualKillmails_NeverMovesLastActiveOrLastKillBack(int derivedDays, int expectedDays)
    {
        var latest = await ResolveAndCommit(-1, derivedDays);

        Assert.Equal(Now.AddDays(expectedDays), latest.LastActiveUtc);
        Assert.Equal(Now.AddDays(expectedDays), latest.LastKillUtc);
    }

    [Fact]
    public async Task Commit_ActivityResolvedFromNewerKillmails_MovesLastActiveAndLastKillForward()
    {
        var latest = await ResolveAndCommit(-10, -1);

        Assert.Equal(Now.AddDays(-1), latest.LastActiveUtc);
        Assert.Equal(Now.AddDays(-1), latest.LastKillUtc);
    }

    private async Task<zKillActivity> ResolveAndCommit(int storedDays, int derivedDays)
    {
        var store = new ScanStore(_database);
        var cache = new zKillActivityCache(_database);
        Write(store, Activity(Now.AddDays(storedDays), Now.AddDays(storedDays)));

        var derived = Activity(Now.AddDays(derivedDays), Now.AddDays(derivedDays));
        var resolution = ScanActivityResolver.Resolve(Lukas, null, await cache.GetAsync(Lukas), derived, null, null, Now);
        Write(store, resolution.Activity!);

        return (await cache.GetAsync(Lukas))!;
    }

    private static void Write(ScanStore store, zKillActivity activity)
    {
        var batch = new ScanWriteBatch();
        batch.AddActivity(activity);

        using var session = store.OpenScanSession();
        store.Commit(session, batch, Threshold, Now);
    }

    private static zKillActivity Activity(DateTimeOffset lastActive, DateTimeOffset lastKill) =>
        new(Lukas, true, 1, 0, lastActive, zKillActivityType.Kill, Now, null, null, null, lastKill);

    private static RawKillmail Killmail(long id, long systemId, params long[] attackers) =>
        new(id, $"h{id}", Now.AddHours(-1), systemId, null, 999, 587, false, false,
            attackers.Select(attacker => new KillmailAttacker(attacker, 98000001, null, 587)).ToList());

    private ScanPipeline Pipeline(Action<string> reach)
    {
        var esi = new FakeEsiClient();

        return new ScanPipeline
        {
            IgnoreList = () => [],
            EsiClient = esi,
            ZkillClient = new FakeZkillClient(reach),
            RequestLimiter = new FakeLimiter(),
            IdentityResolver = new PilotIdentityResolver(esi, new PilotIdentityCache(_database), new EsiEntityNameCache(_database), 1),
            Store = new ScanStore(_database),
            StatisticsCache = new zKillStatisticsCache(_database),
            ActivityCache = new zKillActivityCache(_database),
            EngineClient = new RustRecentStyleClient(new FakeRuntime(), new FakeInputReader()),
            ReferenceData = new SdeReferenceDataStore(_database),
            ZkillMaxConcurrency = 1,
            QualificationFleetThreshold = Threshold,
            RecentSkipWindow = TimeSpan.FromHours(1),
            ApplyRows = (_, _, _) =>
            {
                reach("grid");
                return Task.CompletedTask;
            }
        };
    }

    private void Execute(string sql)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private long Scalar(string sql)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        return Convert.ToInt64(command.ExecuteScalar());
    }

    private long Count(string table) => Scalar($"SELECT COUNT(*) FROM main.{table};");

    private sealed class FakeZkillClient(Action<string> reach) : IzKillScanClient
    {
        public long RequestCount => 0;

        public long TimeoutCount => 0;

        public long RetryCount => 0;

        public long RateLimitedCount => 0;

        public long PausedRejectCount => 0;

        public Task<zKillRecentKillmailResult> GetRecentKillmailsAsync(long characterId, int pastSeconds, CancellationToken cancellationToken = default)
        {
            reach("recent");

            return Task.FromResult(new zKillRecentKillmailResult(zKillRecentKillmailOutcome.Success, [Killmail(1, 30000142, Lukas)]));
        }

        public Task<zKillStatisticsResult> GetStatisticsAsync(long characterId, CancellationToken cancellationToken = default)
        {
            var now = ApplicationClock.UtcNow;
            var statistics = new zKillStatistics
            {
                shipsDestroyed = 5,
                months = new Dictionary<string, zKillStatisticsMonth>
                {
                    ["current"] = new() { Year = now.Year, Month = now.Month, ShipsDestroyed = 5 }
                }
            };

            return Task.FromResult(new zKillStatisticsResult(zKillStatisticsOutcome.Success, statistics));
        }

        public Task<zKillLastKillmailResult> GetLastKillmailAsync(long characterId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class FakeLimiter : IRequestStartLimiter
    {
        public long TotalWaitMilliseconds => 0;

        public bool IsPaused => false;

        public void Pause(TimeSpan duration)
        {
        }

        public Task WaitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeInputReader : IEngineInputReader
    {
        public Task<IReadOnlyList<EnginePilotInputsResult>> ReadPilotInputsAsync(
            IReadOnlyList<long> characterIds,
            ScanTimings? timings = null,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<EnginePilotInputsResult> results = characterIds
                .Select(id => new EnginePilotInputsResult(id, new EnginePilotInputs(id, [], null, null, null), null))
                .ToList();

            return Task.FromResult(results);
        }

        public Task<EngineGroupInputsResult> ReadGroupInputsAsync(
            IReadOnlyList<long> scannedCharacterIds,
            ScanTimings? timings = null,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class FakeRuntime : IKillrightEngineRuntime
    {
        public const int WeekKills = 7;

        public bool IsAvailable => true;

        public Task<string> AnalyzePilotsAsync(string requestJson, CancellationToken cancellationToken = default, ScanTimings? timings = null) =>
            Task.FromResult($"{{\"results\":[{{\"character_id\":{Lukas},\"derived_activity\":{{\"has_public_activity_data\":true,\"kills_week\":{WeekKills}}}}}]}}");

        public Task<string> AnalyzePilotAsync(
            string requestJson,
            CancellationToken cancellationToken = default,
            ScanTimings? timings = null,
            long? timingCharacterId = null) => throw new NotSupportedException();

        public Task<string> DiagnoseGroupDetectionAsync(string requestJson, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<string> DiagnoseThreatAsync(string requestJson, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public void Dispose()
        {
        }
    }

    private sealed class FakeEsiClient : IEsiClient
    {
        public long RequestCount => 0;

        public Task<IReadOnlyDictionary<string, EsiNameLookup>> ResolveNamesAsync(IReadOnlyList<string> exactNames, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<string, EsiNameLookup>>(exactNames.ToDictionary(name => name, name => EsiNameLookup.Matched(Lukas, name)));

        public Task<IReadOnlyDictionary<long, EsiAffiliation>> GetAffiliationsAsync(IReadOnlyList<long> characterIds, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<long, EsiAffiliation>>(new Dictionary<long, EsiAffiliation>());

        public Task<IReadOnlyDictionary<long, string>> GetEntityNamesAsync(IReadOnlyList<long> entityIds, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<long, string>>(new Dictionary<long, string>());

        public Task<EsiCharacterDetails?> GetCharacterDetailsAsync(long characterId, CancellationToken cancellationToken = default) =>
            Task.FromResult<EsiCharacterDetails?>(new EsiCharacterDetails(characterId, "Lukas Naarii", 98000001, null, 0.1, new DateOnly(2018, 1, 1)));

        public Task<Pilot> ResolvePilotAsync(string exactPilotName, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<Pilot>> ResolvePilotsAsync(IEnumerable<string> exactPilotNames, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<EsiResolvedIdentity?> ResolveEntityByExactNameAsync(string exactName, IgnoreEntryType type, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
