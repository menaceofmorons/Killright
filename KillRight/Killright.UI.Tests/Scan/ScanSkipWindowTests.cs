using Killright.Core.zKill;
using Killright.Core.Scan;
using Killright.Integration.zKill;
using Killright.Shared.Killmails;
using Killright.Shared.zKill;
using Killright.Storage.Scan;
using Killright.UI.Configuration;
using Xunit;

namespace Killright.UI.Tests.Scan;

public sealed class ScanSkipWindowTests
{
    private static readonly DateTimeOffset Now = new(2026, 9, 29, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(1, 59, false)]
    [InlineData(1, 60, true)]
    [InlineData(3, 179, false)]
    [InlineData(3, 180, true)]
    public async Task Refresh_CallsOnlyOnceTheConfiguredSkipWindowHasPassed(int windowHours, int minutesSinceLastCall, bool expectedCall)
    {
        var client = new CountingClient();
        var stored = new zKillActivity(1, false, null, null, null, null, Now, null, Now.AddMinutes(-minutesSinceLastCall), null, null);
        var settings = new RecentRefreshSettings { SkipWindowHours = windowHours };

        await RecentKillmailRefresher.RefreshAsync(
            client, 1, 0, stored, new zKillStatistics(), false, new ScanWriteBatch(), Now, settings.SkipWindow, null, CancellationToken.None);

        Assert.Equal(expectedCall ? 1 : 0, client.Calls);
    }

    private sealed class CountingClient : IzKillClient
    {
        public int Calls { get; private set; }

        public long RequestCount => Calls;

        public Task<zKillRecentKillmailResult> GetRecentKillmailsAsync(long characterId, int pastSeconds, CancellationToken cancellationToken = default)
        {
            Calls++;
            return Task.FromResult(new zKillRecentKillmailResult(zKillRecentKillmailOutcome.Success, Array.Empty<RawKillmail>()));
        }

        public Task<zKillStatisticsResult> GetStatisticsAsync(long characterId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<zKillLastKillmailResult> GetLastKillmailAsync(long characterId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }
}
