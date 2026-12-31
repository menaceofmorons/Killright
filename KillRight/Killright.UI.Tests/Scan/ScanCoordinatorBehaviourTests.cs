using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Killright.Core.Models;
using Killright.Integration.Esi;
using Killright.Integration.RateLimiting;
using Killright.Integration.zKill;
using Killright.Shared;
using Killright.Shared.Time;
using Killright.Shared.zKill;
using Killright.Storage.Database;
using Killright.Shared.Diagnostics;
using Killright.Storage.Identity;
using Killright.Storage.Killmails;
using Killright.Storage.Sde;
using Killright.Storage.zKill;
using Killright.Core.Engine;
using Killright.UI.Tests.Analysis;
using Killright.UI.UiState;
using Microsoft.Data.Sqlite;
using Killright.Storage.Scan;
using Killright.Core.RateLimiting;
using Killright.Core.Identity;
using Killright.Core.Esi;
using Killright.Core.Scan;
using Killright.Core.Tests.Engine;
using Killright.UI.Configuration;
using Xunit;

namespace Killright.UI.Tests.Scan;

[Collection(ApplicationClockCollection.Name)]
public sealed class ScanCoordinatorBehaviourTests : IDisposable
{
    private const string Lukas = "Lukas Naarii";
    private const string Tral = "T'ral Vsengne";
    private const string Unknown = "Nobody Here";
    private const string Unanswered = "syMptom NZ";
    private const long LukasId = 95465499;
    private const long TralId = 91321792;
    private const long LukasCorporation = 98000001;
    private const long TralCorporation = 98000002;
    private const int EngineWeekKills = 7;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"scanBehaviour.{Guid.NewGuid():N}.db");
    private readonly KillRightDatabase _database;
    private readonly object _gate = new();
    private readonly List<string> _events = [];
    private readonly List<string> _zkillRequests = [];
    private readonly List<IReadOnlyList<long>> _engineRequests = [];
    private readonly List<IReadOnlyList<long>> _gridUpdates = [];
    private readonly List<Exception> _faults = [];
    private readonly List<IgnoreListEntry> _ignoreList = [];
    private readonly ScanCoordinator _coordinator;

    private Func<string, CancellationToken, Task> _onPoint = (_, _) => Task.CompletedTask;
    private DateTimeOffset _killmailTime = ApplicationClock.UtcNow.AddHours(-1);

    public ScanCoordinatorBehaviourTests()
    {
        _database = new KillRightDatabase(new KillRightDatabaseOptions { DatabasePath = _databasePath });
        _database.EnsureCreated();
        _coordinator = new ScanCoordinator(Pipeline().RunAsync, () => { }, () => { }, _faults.Add);
    }

    public void Dispose()
    {
        using (var connection = _database.OpenConnection())
            SqliteConnection.ClearPool(connection);

        foreach (var suffix in new[] { string.Empty, "-wal", "-shm" })
            File.Delete(_databasePath + suffix);
    }

    [Fact]
    public async Task LatestScanWins_SupersededScanNeverReachesTheGrid()
    {
        var reached = Signal();
        var release = Signal();
        _onPoint = async (point, _) =>
        {
            if (point == "engine" && !reached.Task.IsCompleted)
            {
                reached.SetResult();
                await release.Task;
            }
        };

        var first = _coordinator.Submit([Lukas]);
        await reached.Task.WaitAsync(Timeout);
        var second = _coordinator.Submit([Tral]);
        release.SetResult();
        await Task.WhenAll(first, second).WaitAsync(Timeout);

        Assert.Equal([TralId], Assert.Single(_gridUpdates));
        Assert.Empty(_faults);
    }

    [Fact]
    public async Task CompletedScan_UpdatesTheGridOnceWithEveryPilotInListOrder()
    {
        await Scan(Tral, Lukas);

        Assert.Equal([TralId, LukasId], Assert.Single(_gridUpdates));
    }

    [Fact]
    public async Task Scan_NeverCallsTheLastKillmailLookup()
    {
        await Scan(Tral, Lukas);

        Assert.NotEmpty(_zkillRequests);
        Assert.All(_zkillRequests, request => Assert.True(
            request.Contains("api/stats/", StringComparison.Ordinal) || request.Contains("/pastSeconds/", StringComparison.Ordinal),
            request));
    }

    [Fact]
    public async Task UnresolvedPilots_AreDroppedSilently()
    {
        await Scan(Unknown, Lukas, Unanswered);

        Assert.Equal([LukasId], Assert.Single(_gridUpdates));
        Assert.All(_zkillRequests, request => Assert.Contains($"characterID/{LukasId}/", request));
        Assert.Equal([LukasId], Assert.Single(_engineRequests));
    }

    [Fact]
    public async Task NoNameResolves_LeavesTheGridUnchangedAndEndsTheScan()
    {
        await Scan(Unknown, Unanswered);

        Assert.Empty(_gridUpdates);
        Assert.Empty(_zkillRequests);
        Assert.Empty(_engineRequests);
    }

    [Fact]
    public async Task IgnoreList_RemovesThePilotBeforeAnyZKillCallOrAnalysis()
    {
        _ignoreList.Add(new IgnoreListEntry { Id = TralCorporation, Type = IgnoreEntryType.Corporation, Name = "Ignored Corp" });

        await Scan(Tral, Lukas);

        Assert.NotEmpty(_zkillRequests);
        Assert.DoesNotContain(_zkillRequests, request => request.Contains($"characterID/{TralId}/", StringComparison.Ordinal));
        Assert.Equal([LukasId], Assert.Single(_engineRequests));
        Assert.Equal([LukasId], Assert.Single(_gridUpdates));
    }

    [Fact]
    public async Task EngineCall_CarriesEveryScannedPilotOnceAndOneGroupCallFollows()
    {
        await Scan(Lukas, Tral, Lukas.ToLowerInvariant());

        Assert.Equal([LukasId, TralId], Assert.Single(_engineRequests));
        Assert.Equal(["engine", "group", "grid"], _events.Where(point => point is "engine" or "group" or "grid"));
    }

    [Fact]
    public async Task Scan_CommitsBeforeTheEngineCallAndAgainAfterTheGridUpdate()
    {
        var seen = new Dictionary<string, DatabaseState>();
        _onPoint = async (point, _) =>
        {
            if (point is "engine" or "group" or "grid")
                seen[point] = await ReadDatabase();
        };

        var timings = new ScanTimings();
        await Scan(timings, Lukas, Tral);

        foreach (var point in new[] { "engine", "group", "grid" })
        {
            Assert.Equal(new DatabaseState(2, 2, 2, 2, 0), seen[point]);
        }

        Assert.Equal(new DatabaseState(2, 2, 2, 2, 2), await ReadDatabase());
        Assert.Equal(["scan", "post_engine"], timings.Rows.Where(row => row.Phase == "write_tx").Select(row => row.Tag));
        Assert.Equal(2, timings.Rows.Count(row => row.Phase == "write_commit"));
    }

    [Theory]
    [InlineData("entity-names", "statistics", false, 0)]
    [InlineData("recent", "engine", false, 0)]
    [InlineData("engine", "group", true, 0)]
    [InlineData("group", "grid", true, 0)]
    [InlineData("grid", null, true, 1)]
    public async Task CancelledScan_CommitsNothingFurtherAndStopsBeforeTheNextStage(
        string cancelAt, string? neverReached, bool firstCommitKept, int gridUpdates)
    {
        _onPoint = (point, _) =>
        {
            if (point == cancelAt)
                _coordinator.CancelCurrent();

            return Task.CompletedTask;
        };

        await Scan(Lukas, Tral);

        var state = await ReadDatabase();
        Assert.Contains(cancelAt, _events);
        Assert.True(neverReached is null || !_events.Contains(neverReached));
        Assert.Equal(gridUpdates, _gridUpdates.Count);
        Assert.Equal(firstCommitKept ? 2 : 0, state.Killmails);
        Assert.Equal(firstCommitKept ? 2 : 0, state.Identities);
        Assert.Equal(0, state.EngineActivities);
        Assert.Empty(_faults);
    }

    [Theory]
    [InlineData("details")]
    [InlineData("statistics")]
    [InlineData("recent")]
    public async Task NewList_CancelsTheNetworkCallInFlightAndKeepsNothingOfTheOldScan(string hangAt)
    {
        var hanging = Signal();
        _onPoint = async (point, token) =>
        {
            if (point == hangAt && !hanging.Task.IsCompleted)
            {
                hanging.SetResult();
                await Task.Delay(System.Threading.Timeout.Infinite, token);
            }
        };

        var first = _coordinator.Submit([Lukas]);
        await hanging.Task.WaitAsync(Timeout);
        var second = _coordinator.Submit([Unknown]);
        await Task.WhenAll(first, second).WaitAsync(Timeout);

        Assert.Equal(new DatabaseState(0, 0, 0, 0, 0), await ReadDatabase());
        Assert.Empty(_gridUpdates);
        Assert.Empty(_faults);
    }

    [Fact]
    public async Task Timings_CoverSessionWritePhasesAndZKillCounters()
    {
        var timings = new ScanTimings();

        await Scan(timings, Lukas, Tral);

        var phases = timings.Rows.Select(row => row.Phase).ToList();
        Assert.Contains("db_session_open", phases);
        Assert.Contains("db_session_close", phases);
        Assert.Equal(
            ["write_commit:scan", "write_open:post_engine", "write_commit:post_engine", "write_close:post_engine"],
            timings.Rows.Where(row => row.Phase is "write_open" or "write_commit" or "write_close").Select(row => $"{row.Phase}:{row.Tag}"));

        foreach (var counter in new[] { "zkill_timeouts", "zkill_retries", "zkill_429", "zkill_paused_rejects", "budget_wait_ms" })
            Assert.Contains(ScanTimings.CounterPrefix + counter, phases);

        Assert.DoesNotContain(ScanTimings.CounterPrefix + "limiter_wait_ms", phases);
    }

    [Theory]
    [InlineData("identity_stage", "cache_read")]
    [InlineData("cache_read", "zkill_stage")]
    [InlineData("zkill_stage", "count_esi_calls")]
    [InlineData("count_budget_wait_ms", "write_tx")]
    [InlineData("db_session_close", "engine_batch")]
    [InlineData("engine_batch", "row_build")]
    [InlineData("row_build", "group_attach_total")]
    public async Task CancelledOnAStageBoundary_TheNextStageNeverRuns(string lastStage, string nextStage)
    {
        var boundary = await RowsUpTo(lastStage);
        var recorded = 0;
        var timings = new ScanTimings(() =>
        {
            if (Interlocked.Increment(ref recorded) == boundary)
                _coordinator.CancelCurrent();

            return ApplicationClock.UtcNow;
        });

        await Scan(timings, Lukas, Tral);

        var phases = timings.Rows.Select(row => row.Phase).ToList();
        Assert.Contains(lastStage, phases);
        Assert.DoesNotContain(nextStage, phases);
        Assert.Empty(_gridUpdates);
        Assert.Empty(_faults);
    }

    [Fact]
    public async Task Scan_DoesNotPurgeExpiredKillmails()
    {
        _killmailTime = ApplicationClock.UtcNow.AddYears(-3);

        await Scan(Lukas, Tral);

        Assert.Equal(2, (await ReadDatabase()).Killmails);
        await new RecentKillmailCache(_database, 30).RemoveExpiredAsync();
        Assert.Equal(0, (await ReadDatabase()).Killmails);
    }

    [Fact]
    public async Task Scan_ResolvesIdentitiesOnTheScanDatabaseSession()
    {
        var store = new RecordingScanStore(new ScanStore(_database));
        var identities = new RecordingIdentityCache(new PilotIdentityCache(_database));
        var coordinator = new ScanCoordinator(Pipeline(store, identities).RunAsync, () => { }, () => { }, _faults.Add);

        await coordinator.Submit([Lukas]).WaitAsync(Timeout);

        Assert.Empty(_faults);
        Assert.Same(store.Sessions[0], Assert.Single(identities.Sessions));
    }

    [Fact]
    public async Task Run_RejectsAMissingNameListOrContext()
    {
        var context = new ScanContext(1, CancellationToken.None, () => true);

        await Assert.ThrowsAsync<ArgumentNullException>("pilotNames", () => Pipeline().RunAsync(null!, null, context));
        await Assert.ThrowsAsync<ArgumentNullException>("context", () => Pipeline().RunAsync([Lukas], null, null!));
    }

    [Theory]
    [InlineData(1, 5)]
    [InlineData(2, 1)]
    public async Task Composition_GivesTheIdentityResolverTheEsiLimitAndThePipelineTheZkillLimit(int esiLimit, int zkillLimit)
    {
        var running = 0;
        var peak = 0;
        _onPoint = async (point, _) =>
        {
            if (point != "details")
                return;

            var now = Interlocked.Increment(ref running);

            lock (_gate)
                peak = Math.Max(peak, now);

            await Task.Delay(200);
            Interlocked.Decrement(ref running);
        };

        var settings = new ApplicationSettings
        {
            Network = new NetworkSettings { EsiMaxConcurrency = esiLimit, Zkill = new ZkillSettings { MaxConcurrency = zkillLimit } }
        };
        var basis = Pipeline();
        var resolver = App.CreateIdentityResolver(settings, basis.EsiClient, new PilotIdentityCache(_database), new EsiEntityNameCache(_database));
        var pipeline = MainWindow.CreateScanPipeline(
            settings,
            basis.EsiClient,
            basis.ZkillClient,
            basis.RequestLimiter,
            resolver,
            basis.Store,
            basis.StatisticsCache,
            basis.ActivityCache,
            basis.EngineClient,
            basis.ReferenceData,
            basis.IgnoreList,
            basis.ApplyRows);

        await resolver.ResolveAsync([Lukas, Tral], null, CancellationToken.None).WaitAsync(Timeout);

        Assert.Equal(esiLimit, peak);
        Assert.Equal(zkillLimit, pipeline.ZkillMaxConcurrency);
    }

    private static async Task<int> RowsUpTo(string phase)
    {
        using var uncancelled = new ScanCoordinatorBehaviourTests();
        var timings = new ScanTimings();
        await uncancelled.Scan(timings, Lukas, Tral);

        return timings.Rows.Select(row => row.Phase).ToList().IndexOf(phase) + 1;
    }

    private static TaskCompletionSource Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    private Task Scan(params string[] names) => Scan(null, names);

    private Task Scan(ScanTimings? timings, params string[] names) => _coordinator.Submit(names, timings).WaitAsync(Timeout);

    private async Task Reach(string point, CancellationToken cancellationToken = default)
    {
        lock (_gate)
            _events.Add(point);

        await _onPoint(point, cancellationToken);
    }

    private ScanPipeline Pipeline(IScanStore? store = null, IPilotIdentityCache? identities = null)
    {
        var esi = new FakeEsiClient(this);
        var limiter = new FakeLimiter();
        var referenceData = new SdeReferenceDataStore(_database);

        return new ScanPipeline
        {
            IgnoreList = () => _ignoreList,
            EsiClient = esi,
            ZkillClient = new zKillClient(
                new HttpClient(new ZkillHandler(this)),
                new zKillClientOptions { RequestTimeout = TimeSpan.FromMinutes(1) },
                limiter),
            RequestLimiter = limiter,
            IdentityResolver = new PilotIdentityResolver(esi, identities ?? new PilotIdentityCache(_database), new EsiEntityNameCache(_database), 8),
            Store = store ?? new ScanStore(_database),
            StatisticsCache = new zKillStatisticsCache(_database),
            ActivityCache = new zKillActivityCache(_database),
            EngineClient = new RustRecentStyleClient(new FakeRuntime(this), new FakeEngineInputReader()),
            ReferenceData = referenceData,
            ZkillMaxConcurrency = 4,
            QualificationFleetThreshold = 11,
            RecentSkipWindow = TimeSpan.FromHours(1),
            ApplyRows = ApplyRows
        };
    }

    private async Task ApplyRows(IReadOnlyList<ScanPilotResult> results, ScanContext context, ScanTimings? timings)
    {
        if (context.IsCurrent())
            _gridUpdates.Add(results.Select(result => result.Pilot.CharacterId!.Value).ToList());

        await Reach("grid");
    }

    private async Task<DatabaseState> ReadDatabase()
    {
        long[] ids = [LukasId, TralId];
        var keys = new[] { PilotIdentityCacheRecord.NormalizeInputName(Lukas), PilotIdentityCacheRecord.NormalizeInputName(Tral) };
        var identities = await new PilotIdentityCache(_database).GetRecordsAsync(keys, null, CancellationToken.None);
        var statistics = await new zKillStatisticsCache(_database).GetManyAsync(ids, TimeSpan.FromDays(30));
        var activities = await new zKillActivityCache(_database).GetManyAsync(ids);

        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM main.zkill_killmails;";

        return new DatabaseState(
            identities.Count,
            statistics.Count,
            Convert.ToInt32(command.ExecuteScalar()),
            activities.Values.Count(activity => activity.LastSuccessfulRecentCallUtc is not null),
            activities.Values.Count(activity => activity.KillsWeek == EngineWeekKills));
    }

    private sealed record DatabaseState(int Identities, int Statistics, int Killmails, int RecentCallTimes, int EngineActivities);

    private sealed class ZkillHandler(ScanCoordinatorBehaviourTests owner) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var uri = request.RequestUri!.ToString();

            lock (owner._gate)
                owner._zkillRequests.Add(uri);

            var isStatistics = uri.Contains("api/stats/", StringComparison.Ordinal);
            await owner.Reach(isStatistics ? "statistics" : "recent", cancellationToken);

            var body = isStatistics ? Statistics() : uri.Contains("/page/2/", StringComparison.Ordinal) ? "[]" : Killmails(uri);

            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }

        private static string Statistics()
        {
            var now = ApplicationClock.UtcNow;
            var month = $"\"year\":{now.Year},\"month\":{now.Month},\"shipsLost\":1,\"shipsDestroyed\":5";

            return "{\"shipsDestroyed\":120,\"shipsLost\":12,\"months\":{\"current\":{" + month + "}}}";
        }

        private string Killmails(string uri)
        {
            var id = Regex.Match(uri, @"characterID/(\d+)/").Groups[1].Value;

            return $$$"""[{"killmail_id":{{{id}}},"killmail_time":"{{{owner._killmailTime:yyyy-MM-ddTHH:mm:ssZ}}}","solar_system_id":30000142,"victim":{"character_id":999,"ship_type_id":587},"attackers":[],"zkb":{"hash":"h{{{id}}}","locationID":40000001,"solo":true,"npc":false}}]""";
        }
    }

    private sealed class RecordingScanStore(IScanStore inner) : IScanStore
    {
        public List<IScanSession> Sessions { get; } = [];

        public IScanSession OpenScanSession()
        {
            var session = inner.OpenScanSession();
            Sessions.Add(session);
            return session;
        }

        public void Commit(
            IScanSession session,
            ScanWriteBatch batch,
            int qualificationFleetThreshold,
            DateTimeOffset cachedAtUtc,
            ScanTimings? timings = null,
            string? tag = null) =>
            inner.Commit(session, batch, qualificationFleetThreshold, cachedAtUtc, timings, tag);
    }

    private sealed class RecordingIdentityCache(IPilotIdentityCache inner) : IPilotIdentityCache
    {
        public List<IScanSession?> Sessions { get; } = [];

        public Task<IReadOnlyDictionary<string, PilotIdentityCacheRecord>> GetRecordsAsync(
            IReadOnlyCollection<string> inputNames,
            IScanSession? session = null,
            CancellationToken cancellationToken = default)
        {
            Sessions.Add(session);
            return inner.GetRecordsAsync(inputNames, session, cancellationToken);
        }

        public Task<Pilot?> GetAsync(string inputName, TimeSpan maximumAge, CancellationToken cancellationToken = default) =>
            inner.GetAsync(inputName, maximumAge, cancellationToken);

        public Task UpsertAsync(Pilot pilot, CancellationToken cancellationToken = default) => inner.UpsertAsync(pilot, cancellationToken);

        public Task<DateOnly?> GetBirthdayAsync(string inputName, CancellationToken cancellationToken = default) =>
            inner.GetBirthdayAsync(inputName, cancellationToken);

        public Task<PilotIdentityCacheRecord?> GetRecordAsync(string inputName, CancellationToken cancellationToken = default) =>
            inner.GetRecordAsync(inputName, cancellationToken);

        public Task UpsertRecordAsync(PilotIdentityCacheRecord record, CancellationToken cancellationToken = default) =>
            inner.UpsertRecordAsync(record, cancellationToken);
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

    private sealed class FakeRuntime(ScanCoordinatorBehaviourTests owner) : IKillrightEngineRuntime
    {
        public bool IsAvailable => true;

        public async Task<string> AnalyzePilotsAsync(string requestJson, CancellationToken cancellationToken = default, ScanTimings? timings = null)
        {
            using var request = JsonDocument.Parse(requestJson);
            var ids = request.RootElement.GetProperty("character_ids").EnumerateArray().Select(id => id.GetInt64()).ToList();
            owner._engineRequests.Add(ids);
            await owner.Reach("engine");

            var results = ids.Select(id => $"{{\"character_id\":{id},\"recent_style\":\"solo\",\"is_recent_podder\":false,\"threat\":{{\"score\":30}},"
                + $"\"derived_activity\":{{\"has_public_activity_data\":true,\"kills_week\":{EngineWeekKills},\"solo_week\":1}}}}");

            return "{\"results\":[" + string.Join(",", results) + "]}";
        }

        public async Task<string> AnalyzePilotAsync(
            string requestJson,
            CancellationToken cancellationToken = default,
            ScanTimings? timings = null,
            long? timingCharacterId = null)
        {
            await owner.Reach("group");

            return "{\"group_detection\":{\"relationships\":[]}}";
        }

        public Task<string> DiagnoseGroupDetectionAsync(string requestJson, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<string> DiagnoseThreatAsync(string requestJson, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public void Dispose()
        {
        }
    }

    private sealed class FakeEsiClient(ScanCoordinatorBehaviourTests owner) : IEsiClient
    {
        private static readonly Dictionary<string, (long Id, long Corporation)> Characters = new(StringComparer.OrdinalIgnoreCase)
        {
            [Lukas] = (LukasId, LukasCorporation),
            [Tral] = (TralId, TralCorporation)
        };

        public long RequestCount => 0;

        public Task<IReadOnlyDictionary<string, EsiNameLookup>> ResolveNamesAsync(IReadOnlyList<string> exactNames, CancellationToken cancellationToken = default)
        {
            IReadOnlyDictionary<string, EsiNameLookup> result = exactNames
                .Where(name => name != Unanswered)
                .ToDictionary(
                    name => name,
                    name => Characters.TryGetValue(name, out var character) ? EsiNameLookup.Matched(character.Id, name) : EsiNameLookup.NoMatch,
                    StringComparer.OrdinalIgnoreCase);

            return Task.FromResult(result);
        }

        public Task<IReadOnlyDictionary<long, EsiAffiliation>> GetAffiliationsAsync(IReadOnlyList<long> characterIds, CancellationToken cancellationToken = default)
        {
            IReadOnlyDictionary<long, EsiAffiliation> result = characterIds.ToDictionary(
                id => id,
                id => new EsiAffiliation(id, Characters.Values.First(character => character.Id == id).Corporation, null));

            return Task.FromResult(result);
        }

        public async Task<EsiCharacterDetails?> GetCharacterDetailsAsync(long characterId, CancellationToken cancellationToken = default)
        {
            await owner.Reach("details", cancellationToken);
            var character = Characters.First(pair => pair.Value.Id == characterId);

            return new EsiCharacterDetails(characterId, character.Key, character.Value.Corporation, null, 0.1, new DateOnly(2018, 1, 1), null);
        }

        public async Task<IReadOnlyDictionary<long, string>> GetEntityNamesAsync(IReadOnlyList<long> entityIds, CancellationToken cancellationToken = default)
        {
            await owner.Reach("entity-names", cancellationToken);

            return entityIds.ToDictionary(id => id, id => $"Corp {id}");
        }

        public Task<Pilot> ResolvePilotAsync(string exactPilotName, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<Pilot>> ResolvePilotsAsync(IEnumerable<string> exactPilotNames, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<EsiResolvedIdentity?> ResolveEntityByExactNameAsync(string exactName, IgnoreEntryType type, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
