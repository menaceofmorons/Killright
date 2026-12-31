using Killright.Core.Killmails;
using Killright.Integration.zKill;
using Killright.Shared.zKill;
using Killright.Storage.Killmails;
using Killright.UI.Configuration;
using Killright.UI.Scan;
using Xunit;

namespace Killright.UI.Tests.Scan;

public sealed class PurgeIntervalTests
{
    private static readonly DateTimeOffset Start = new(2026, 9, 29, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(1, 60, false)]
    [InlineData(1, 61, true)]
    [InlineData(6, 360, false)]
    [InlineData(6, 361, true)]
    public async Task PostScanPass_FollowsTheConfiguredInterval(int intervalHours, int minutesSinceLastPass, bool expected)
    {
        var now = Start;
        var scheduler = new KillmailPurgeScheduler(
            new EmptyCache(),
            () => now,
            postScanInterval: new PurgeSettings { MinimumIntervalHours = intervalHours }.MinimumInterval);
        await scheduler.RunStartupPassAsync();
        now = Start.AddMinutes(minutesSinceLastPass);

        var ran = await scheduler.RunPostScanPassAsync();

        Assert.Equal(expected, ran);
    }

    private sealed class EmptyCache : IRecentKillmailCache
    {
        public Task RemoveExpiredAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<zKillActivity> GetDerivedActivityAsync(long characterId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<PilotRecentKillmail?> GetMostRecentKillmailAsync(long characterId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }
}
