using System.Windows;
using Killright.Core.InfoSheet;
using Killright.Core.Killmails;
using Killright.Core.zKill;
using Killright.Integration.zKill;
using Killright.Shared.Killmails;
using Killright.Shared.zKill;
using Killright.Storage.Killmails;
using Killright.Storage.zKill;
using Killright.UI.InfoSheet;
using Killright.UI.Resources;
using Killright.UI.ViewModels;
using Xunit;

namespace Killright.UI.Tests.InfoSheet;

public sealed class LastActivityBehaviourTests
{
    private const long Pilot = 2116955190;
    private static readonly DateTimeOffset Now = new(2026, 9, 30, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(-9, -2, "2026-09-28 12:00")]
    [InlineData(-2, -9, "2026-09-28 12:00")]
    public async Task LastActivity_ShowsTheLaterOfTheLookupAndTheLocalKillmail(int lookupDays, int localDays, string expected)
    {
        var fixture = new Fixture
        {
            LookupResult = Loss(Now.AddDays(lookupDays)),
            Local = new PilotRecentKillmail(Now.AddDays(localDays), zKillActivityType.Loss, 30001586, 623, null, null, null)
        };

        var viewModel = await fixture.OpenAsync();

        Assert.Equal(expected, viewModel.LastActivityDateTimeValue);
        Assert.Equal(Visibility.Visible, viewModel.LastActivityBodyVisibility);
    }

    [Fact]
    public async Task LastActivity_NoNonPodKillmail_ShowsAnEmptyBody()
    {
        var fixture = new Fixture { LookupResult = new zKillLastKillmailResult(zKillLastKillmailOutcome.Success, null, null) };

        var viewModel = await fixture.OpenAsync();

        Assert.Equal(Visibility.Collapsed, viewModel.LastActivityBodyVisibility);
        Assert.Equal(string.Empty, viewModel.LastActivityDateTimeValue);
        Assert.Equal(Visibility.Collapsed, viewModel.ErrorLineVisibility);
    }

    [Fact]
    public async Task LastActivity_LookupFails_ShowsPlaceholdersAndErrorAndRetriesOnNextOpen()
    {
        var fixture = new Fixture { LookupResult = new zKillLastKillmailResult(zKillLastKillmailOutcome.Failure, null, null) };

        var first = await fixture.OpenAsync();

        Assert.Equal("Error loading Last Activity", first.ErrorLine);
        Assert.Equal(Visibility.Visible, first.ErrorLineVisibility);
        Assert.Equal(Visibility.Visible, first.LastActivityBodyVisibility);
        Assert.All(
            new[]
            {
                first.LastActivityDateTimeValue,
                first.LastActivityKillLossValue,
                first.LastActivitySystemValue,
                first.LastActivityShipValue
            },
            value => Assert.Equal(UiText.PlaceholderDash, value));

        fixture.LookupResult = Loss(Now.AddDays(-3));
        var second = await fixture.OpenAsync();

        Assert.Equal(2, fixture.Lookups);
        Assert.Equal("2026-09-27 12:00", second.LastActivityDateTimeValue);
        Assert.Equal(Visibility.Collapsed, second.ErrorLineVisibility);
    }

    private static zKillLastKillmailResult Loss(DateTimeOffset killTime)
    {
        var raw = new RawKillmail(1, "hash", killTime, 30001586, null, Pilot, 623, false, false, []);

        return new zKillLastKillmailResult(zKillLastKillmailOutcome.Success, raw, zKillActivityType.Loss);
    }

    private sealed class Fixture : IzKillClient, IPilotLastKillmailCache, IRecentKillmailCache
    {
        private readonly PilotLastActivityResolver _resolver;
        private PilotLastKillmailRecord? _cached;

        public Fixture()
        {
            _resolver = new PilotLastActivityResolver(this, this, this, () => Now);
        }

        public required zKillLastKillmailResult LookupResult { get; set; }

        public PilotRecentKillmail? Local { get; init; }

        public int Lookups { get; private set; }

        public long RequestCount => Lookups;

        public async Task<InfoSheetViewModel> OpenAsync()
        {
            var viewModel = new InfoSheetViewModel(
                new PilotReportRow { CharacterId = Pilot, InputName = "Pilot", Pilot = "Pilot" },
                developerModeRevealed: false,
                _ => Task.FromResult<InfoSheetTotals?>(null),
                _ => Task.FromResult<DateOnly?>(null),
                async characterId => PilotLastActivitySummaryBuilder.Build(
                    (await _resolver.ResolveAsync(characterId)).Killmail,
                    null));

            await viewModel.LoadAsync();
            return viewModel;
        }

        public Task<zKillLastKillmailResult> GetLastKillmailAsync(long characterId, CancellationToken cancellationToken = default)
        {
            Lookups++;
            return Task.FromResult(LookupResult);
        }

        public Task<zKillRecentKillmailResult> GetRecentKillmailsAsync(long characterId, int pastSeconds, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<zKillStatisticsResult> GetStatisticsAsync(long characterId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<PilotLastKillmailRecord?> GetAsync(long characterId, CancellationToken cancellationToken = default)
            => Task.FromResult(_cached);

        public Task UpsertAsync(PilotLastKillmailRecord record, CancellationToken cancellationToken = default)
        {
            _cached = record;
            return Task.CompletedTask;
        }

        public Task<PilotRecentKillmail?> GetMostRecentKillmailAsync(long characterId, CancellationToken cancellationToken = default)
            => Task.FromResult(Local);

        public Task RemoveExpiredAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
