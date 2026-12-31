using System.Globalization;
using Killright.Core.InfoSheet;
using Killright.Core.zKill;
using Killright.Core.Scan;
using Killright.Core.Models;
using Killright.Core.Style;
using Killright.Integration.zKill;
using Killright.Shared;
using Killright.Shared.Killmails;
using Killright.Shared.zKill;
using Killright.Storage.Database;
using Killright.Storage.Killmails;
using Killright.Storage.zKill;
using Killright.UI.InfoSheet;
using Killright.UI.ViewModels;
using Xunit;

namespace Killright.UI.Tests;

public sealed class WorkStream21IntegrationTests
{
    private const long PilotId = 2116955190;

    [Fact]
    public async Task LastActivityWithARowMissingItsKillTime_LooksUpOnceRepairsTheRowAndThenReusesIt()
    {
        using var database = new TemporaryDatabase();
        var now = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        InsertRowWithoutKillTime(database.Database, now);

        var client = new LossClient(now.AddDays(-3));
        var cache = new PilotLastKillmailCache(database.Database);
        var resolver = new PilotLastActivityResolver(
            client,
            cache,
            new RecentKillmailCache(database.Database, 14),
            () => now);

        var first = await resolver.ResolveAsync(PilotId);
        var second = await resolver.ResolveAsync(PilotId);

        Assert.Equal(PilotLastActivitySource.Live, first.Source);
        Assert.Equal(PilotLastActivitySource.Cache, second.Source);
        Assert.Equal(1, client.RequestCount);
        Assert.Equal(now.AddDays(-3), first.Killmail!.KillTimeUtc);
        Assert.Equal(first.Killmail, second.Killmail);
    }

    [Fact]
    public async Task StoredWeekCountsWithAnOldLastKill_ShowAsZeroOnTheRowAndAreStoredAsZero()
    {
        using var database = new TemporaryDatabase();
        var now = DateTimeOffset.UtcNow;
        var cache = new zKillActivityCache(database.Database);
        await cache.UpsertAsync(new zKillActivity(PilotId, true, 3, 2, now.AddDays(-8), zKillActivityType.Kill, now.AddDays(-8))
        {
            LastKillUtc = now.AddDays(-8)
        });

        var resolution = ScanActivityResolver.Resolve(PilotId, null, await cache.GetAsync(PilotId), null, null, null, now);
        await cache.UpsertAsync(resolution.Activity!);
        var row = PilotReportRowFactory.FromPilot(
            new Pilot
            {
                InputName = "Lukas",
                CharacterId = PilotId,
                CharacterName = "Lukas",
                VerifyStatus = VerifyStatus.Partial
            },
            resolution.Activity,
            null,
            StyleClassification.Unknown,
            false,
            "Unk",
            false,
            false,
            null);
        var stored = await cache.GetAsync(PilotId);

        Assert.Equal("-/-", row.Week);
        Assert.Equal("0", row.Kills);
        Assert.Equal("0", row.Solos);
        Assert.Equal(0, stored!.KillsWeek);
        Assert.Equal(0, stored.SoloWeek);
    }

    private static void InsertRowWithoutKillTime(KillRightDatabase database, DateTimeOffset checkedAt)
    {
        using var connection = database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = string.Create(CultureInfo.InvariantCulture, $"""
            INSERT INTO main.pilot_last_killmail_cache (character_id, has_killmail, killmail_id, kill_time_utc, activity_type, system_id, checked_at_utc)
            VALUES ({PilotId}, 1, 138772243, NULL, 'Kill', 30001586, {checkedAt.ToUnixTimeSeconds()});
            """);
        command.ExecuteNonQuery();
    }

    private sealed class TemporaryDatabase : IDisposable
    {
        private readonly string _path = Path.Combine(Path.GetTempPath(), $"workStream21.{Guid.NewGuid():N}.db");

        public TemporaryDatabase()
        {
            Database = new KillRightDatabase(new KillRightDatabaseOptions { DatabasePath = _path });
            Database.EnsureCreated();
        }

        public KillRightDatabase Database { get; }

        public void Dispose()
        {
            Database.Close();
            File.Delete(_path);
        }
    }

    private sealed class LossClient : IzKillClient
    {
        private readonly DateTimeOffset _killTime;

        public LossClient(DateTimeOffset killTime) => _killTime = killTime;

        public long RequestCount { get; private set; }

        public Task<zKillLastKillmailResult> GetLastKillmailAsync(long characterId, CancellationToken cancellationToken = default)
        {
            RequestCount++;
            var killmail = new RawKillmail(138775003, "hash", _killTime, 30001586, null, characterId, 623, false, false, []);

            return Task.FromResult(new zKillLastKillmailResult(zKillLastKillmailOutcome.Success, killmail, zKillActivityType.Loss));
        }

        public Task<zKillRecentKillmailResult> GetRecentKillmailsAsync(long characterId, int pastSeconds, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<zKillStatisticsResult> GetStatisticsAsync(long characterId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }
}
