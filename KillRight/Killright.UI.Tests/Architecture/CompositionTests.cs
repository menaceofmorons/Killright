using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using Killright.Core.InfoSheet;
using Killright.Integration.Esi;
using Killright.Integration.RateLimiting;
using Killright.Integration.Sde;
using Killright.Integration.zKill;
using Killright.Shared.Diagnostics;
using Killright.Shared.Time;
using Killright.Storage.Database;
using Killright.Storage.Identity;
using Killright.UI.Configuration;
using Killright.UI.Tests.Scan;
using Xunit;

namespace Killright.UI.Tests.Architecture;

public sealed class CompositionTests
{
    private static readonly IReadOnlyList<Instruction> Startup =
        CompiledCalls.Of(typeof(App).GetMethod("OnStartup", BindingFlags.Instance | BindingFlags.NonPublic)!);

    [Fact]
    public void Startup_GivesTheZkillClientAnUnlimitedHttpTimeoutAndTheRollingBudgetFromSettings()
    {
        Assert.True(Startup.Uses(typeof(Timeout), nameof(Timeout.InfiniteTimeSpan)));

        var budget = Startup.ArgumentsOf(typeof(RollingWindowRequestBudget));
        Assert.True(Startup.Construction(typeof(RollingWindowRequestBudget)) < Startup.Construction(typeof(zKillClient)));
        Assert.True(budget.Uses(typeof(ZkillSettings), "get_" + nameof(ZkillSettings.RequestBudget)));
        Assert.True(budget.Uses(typeof(ZkillSettings), "get_" + nameof(ZkillSettings.BudgetWindowSeconds)));
        Assert.DoesNotContain(Startup, instruction => instruction.Member?.DeclaringType?.Name == "RequestStartLimiter");
    }

    [Theory]
    [InlineData(typeof(SdeClient))]
    [InlineData(typeof(EsiClient))]
    [InlineData(typeof(zKillClient))]
    [InlineData(typeof(InfoSheetReader))]
    public void Startup_GivesEachClientAndTheInfoSheetReaderTheFailureLog(Type client)
    {
        Assert.True(Startup.ArgumentsOf(client).Uses(typeof(EngineFailureLog), nameof(EngineFailureLog.Record)));
    }

    [Fact]
    public void Startup_DecompressesSdeAndZkillResponses()
    {
        Assert.True(Startup.Uses(typeof(SdeHttpClientFactory), nameof(SdeHttpClientFactory.Create)));

        var setter = Startup.Select((instruction, index) => (instruction, index))
            .Single(entry => entry.instruction.Member?.Name == "set_" + nameof(HttpClientHandler.AutomaticDecompression));
        var methods = (DecompressionMethods)Startup[setter.index - 1].Constant!.Value;

        Assert.True(methods.HasFlag(DecompressionMethods.GZip));
    }

    [Fact]
    public void Startup_SetsNoUserAgentOfItsOwn()
    {
        Assert.DoesNotContain(Startup, instruction => instruction.Member?.Name == "get_" + nameof(HttpRequestHeaders.UserAgent));
    }

    [Collection(ApplicationClockCollection.Name)]
    public sealed class IdentityResolverComposition
    {
        [Fact]
        public async Task CreateIdentityResolver_StampsCachedPilotsFromTheApplicationClock()
        {
            var path = Path.Combine(Path.GetTempPath(), $"composition.{Guid.NewGuid():N}.db");
            var database = new KillRightDatabase(new KillRightDatabaseOptions { DatabasePath = path });
            database.EnsureCreated();
            var identities = new PilotIdentityCache(database);
            var esi = new ScanPipelineIntegrationTests.SeededEsiClient();
            esi.Add("Alpha", 1, 98000001);
            var settings = ApplicationSettingsLoader.Load(ApplicationSettingsLoader.GetDefaultSettingsPath()).Settings!;

            try
            {
                ApplicationClock.SetOffsetDays(30);

                await App.CreateIdentityResolver(settings, esi, identities, new EsiEntityNameCache(database)).ResolveAsync(["Alpha"]);

                var record = await identities.GetRecordAsync("Alpha");
                Assert.True((record!.CachedAtUtc - ApplicationClock.UtcNow.UtcDateTime).Duration() < TimeSpan.FromMinutes(5));
            }
            finally
            {
                ApplicationClock.Reset();
                database.Close();
                File.Delete(path);
            }
        }
    }
}
