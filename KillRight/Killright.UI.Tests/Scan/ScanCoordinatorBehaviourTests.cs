using System.Net;
using System.Text;
using Killright.Core.Models;
using Killright.Integration.Esi;
using Killright.Integration.zKill;
using Killright.Shared;
using Killright.Shared.Time;
using Killright.Shared.zKill;
using Killright.Storage.Database;
using Killright.Storage.Identity;
using Killright.Storage.Scan;
using Killright.Storage.zKill;
using Killright.UI.Scan;
using Microsoft.Data.Sqlite;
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
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"scanBehaviour.{Guid.NewGuid():N}.db");
    private readonly KillRightDatabase _database;

    public ScanCoordinatorBehaviourTests()
    {
        _database = new KillRightDatabase(new KillRightDatabaseOptions { DatabasePath = _databasePath });
        _database.EnsureCreated();
    }

    public void Dispose()
    {
        using (var connection = _database.OpenConnection())
            SqliteConnection.ClearPool(connection);

        foreach (var suffix in new[] { string.Empty, "-wal", "-shm" })
            File.Delete(_databasePath + suffix);
    }

    [Fact]
    public async Task LatestScanWins_OnlyTheLastSubmittedListPassesTheGridUpdateGuard()
    {
        var gridUpdates = new List<string>();
        var firstStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var coordinator = new ScanCoordinator(
            async (names, _, context) =>
            {
                if (names[0] == Lukas)
                {
                    firstStarted.SetResult();
                    await release.Task;
                }

                if (context.IsCurrent())
                    lock (gridUpdates)
                        gridUpdates.Add(names[0]);
            },
            () => { },
            () => { });

        var first = coordinator.Submit([Lukas]);
        await firstStarted.Task.WaitAsync(Timeout);
        var second = coordinator.Submit([Tral]);
        var third = coordinator.Submit([Unanswered]);
        release.SetResult();
        await Task.WhenAll(first, second, third).WaitAsync(Timeout);

        Assert.Equal([Unanswered], gridUpdates);
    }

    [Fact]
    public async Task UnresolvedPilots_AreDroppedSilentlyAndTheRestKeepListOrder()
    {
        var resolved = await Resolver(new FakeEsiClient()).ResolveAsync([Tral, Unknown, Unanswered, Lukas]);

        var selected = ScanPilotSelector.SelectForAnalysis(resolved, []);

        Assert.Equal([TralId, LukasId], selected.Select(pilot => pilot.CharacterId!.Value).ToArray());
    }

    [Fact]
    public async Task NoNameResolves_LeavesNothingToScan()
    {
        var resolved = await Resolver(new FakeEsiClient()).ResolveAsync([Unknown, Unanswered]);

        Assert.Empty(ScanPilotSelector.SelectForAnalysis(resolved, []));
    }

    [Fact]
    public async Task IdentityStatisticsAndKillmails_ReachTheDatabaseOnlyWithTheFirstCommit()
    {
        var now = ApplicationClock.UtcNow;
        var writes = new ScanWriteBatch();
        var statistics = StatisticsWithCurrentMonth(now);

        await Resolver(new FakeEsiClient()).ResolveAsync([Lukas], writes: writes);
        writes.AddStatistics(new PendingStatistics(LukasId, statistics, "gang", false, now));
        var outcome = await RecentKillmailRefresher.RefreshAsync(
            new zKillClient(new HttpClient(new KillmailHandler())),
            LukasId, 0, null, statistics, true, writes, now, TimeSpan.FromHours(1), null, CancellationToken.None);

        Assert.False(outcome.Failed);
        Assert.Empty(await ReadIdentities());
        Assert.Empty(await ReadStatistics());
        Assert.Equal(0, CountKillmails());

        using (var session = _database.OpenScanSession())
            ScanWriter.Commit(session, writes, 11, now);

        Assert.Single(await ReadIdentities());
        Assert.Single(await ReadStatistics());
        Assert.Equal(1, CountKillmails());
    }

    [Fact]
    public async Task NewListDuringIdentityStage_CancelsItAndNothingOfTheCancelledScanIsKept()
    {
        var esi = new FakeEsiClient { HangingName = Lukas };
        var resolver = Resolver(esi);
        var batches = new Dictionary<string, ScanWriteBatch>();
        var committed = new List<string>();
        var coordinator = new ScanCoordinator(
            async (names, _, context) =>
            {
                var writes = new ScanWriteBatch();

                lock (batches)
                    batches[names[0]] = writes;

                await resolver.ResolveAsync(names, cancellationToken: context.Token, writes: writes);
                context.Token.ThrowIfCancellationRequested();

                lock (committed)
                    committed.Add(names[0]);
            },
            () => { },
            () => { });

        var first = coordinator.Submit([Lukas]);
        await esi.Hanging.Task.WaitAsync(Timeout);
        var second = coordinator.Submit([Tral]);
        await Task.WhenAll(first, second).WaitAsync(Timeout);

        Assert.True(batches[Lukas].IsEmpty);
        Assert.Equal([Tral], committed);
        Assert.Empty(await ReadIdentities());
    }

    private PilotIdentityResolver Resolver(IEsiClient esi) =>
        new(esi, new PilotIdentityCache(_database), new EsiEntityNameCache(_database), 8);

    private async Task<IReadOnlyCollection<string>> ReadIdentities()
    {
        var keys = new[] { PilotIdentityCacheRecord.NormalizeInputName(Lukas), PilotIdentityCacheRecord.NormalizeInputName(Tral) };

        return (await new PilotIdentityCache(_database).GetRecordsAsync(keys, null, CancellationToken.None)).Keys.ToList();
    }

    private async Task<IReadOnlyDictionary<long, zKillStatistics>> ReadStatistics() =>
        await new zKillStatisticsCache(_database).GetManyAsync([LukasId], TimeSpan.FromDays(30));

    private int CountKillmails()
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM main.zkill_killmails;";

        return Convert.ToInt32(command.ExecuteScalar());
    }

    private static zKillStatistics StatisticsWithCurrentMonth(DateTimeOffset now) => new()
    {
        shipsDestroyed = 120,
        shipsLost = 12,
        months = new Dictionary<string, zKillStatisticsMonth>
        {
            ["current"] = new() { Year = now.Year, Month = now.Month, ShipsDestroyed = 5, ShipsLost = 1 }
        }
    };

    private sealed class KillmailHandler : HttpMessageHandler
    {
        private const string Page =
            """[{"killmail_id":1,"killmail_time":"2026-09-20T10:00:00Z","solar_system_id":30000142,"victim":{"character_id":999,"ship_type_id":587},"attackers":[],"zkb":{"hash":"h1","locationID":40000001,"solo":true,"npc":false}}]""";

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.RequestUri!.ToString().Contains("/page/2/", StringComparison.Ordinal) ? "[]" : Page;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
        }
    }

    private sealed class FakeEsiClient : IEsiClient
    {
        private static readonly Dictionary<string, long> Characters = new(StringComparer.OrdinalIgnoreCase)
        {
            [Lukas] = LukasId,
            [Tral] = TralId
        };

        public string? HangingName { get; init; }

        public TaskCompletionSource Hanging { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public long RequestCount => 0;

        public Task<IReadOnlyDictionary<string, EsiNameLookup>> ResolveNamesAsync(IReadOnlyList<string> exactNames, CancellationToken cancellationToken = default)
        {
            IReadOnlyDictionary<string, EsiNameLookup> result = exactNames
                .Where(name => name != Unanswered)
                .ToDictionary(
                    name => name,
                    name => Characters.TryGetValue(name, out var id) ? EsiNameLookup.Matched(id, name) : EsiNameLookup.NoMatch,
                    StringComparer.OrdinalIgnoreCase);

            return Task.FromResult(result);
        }

        public Task<IReadOnlyDictionary<long, EsiAffiliation>> GetAffiliationsAsync(IReadOnlyList<long> characterIds, CancellationToken cancellationToken = default)
        {
            IReadOnlyDictionary<long, EsiAffiliation> result = characterIds.ToDictionary(id => id, id => new EsiAffiliation(id, 98000001, null));

            return Task.FromResult(result);
        }

        public async Task<EsiCharacterDetails?> GetCharacterDetailsAsync(long characterId, CancellationToken cancellationToken = default)
        {
            var name = Characters.First(character => character.Value == characterId).Key;

            if (name == HangingName)
            {
                Hanging.TrySetResult();
                await Task.Delay(System.Threading.Timeout.Infinite, cancellationToken);
            }

            return new EsiCharacterDetails(characterId, name, 98000001, null, 0.1, new DateOnly(2018, 1, 1), null);
        }

        public Task<IReadOnlyDictionary<long, string>> GetEntityNamesAsync(IReadOnlyList<long> entityIds, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<long, string>>(new Dictionary<long, string>());

        public Task<Pilot> ResolvePilotAsync(string exactPilotName, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<Pilot>> ResolvePilotsAsync(IEnumerable<string> exactPilotNames, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<EsiResolvedIdentity?> ResolveEntityByExactNameAsync(string exactName, IgnoreEntryType type, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
