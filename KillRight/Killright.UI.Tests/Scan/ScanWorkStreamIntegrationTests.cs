using Killright.Core.Engine;
using Killright.Core.RateLimiting;
using Killright.Core.Scan;
using Killright.Integration.zKill;
using Killright.Shared.Diagnostics;
using Killright.Storage.Database;
using Killright.Storage.Engine;
using Killright.Storage.Identity;
using Killright.Storage.Killmails;
using Killright.Storage.Scan;
using Killright.Storage.Sde;
using Killright.Storage.zKill;
using Killright.UI.Configuration;
using Killright.UI.Resources;
using Killright.UI.Scan;
using Killright.UI.Tests.Analysis;
using Killright.UI.ViewModels;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Killright.UI.Tests.Scan;

[Collection(ApplicationClockCollection.Name)]
public sealed class ScanWorkStreamIntegrationTests : IDisposable
{
    private const string Lukas = "Lukas Naarii";
    private const string Tral = "T'ral Vsengne";
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan ShutdownWait = TimeSpan.FromSeconds(5);

    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"scanWorkStream.{Guid.NewGuid():N}.db");
    private readonly KillRightDatabase _database;
    private readonly KillrightEngineRuntime _runtime;
    private readonly KillmailPurgeScheduler _purge;
    private readonly ScanIntake _intake;
    private readonly GatedHandler _zkill;
    private readonly List<IReadOnlyList<PilotReportRow>> _gridUpdates = [];
    private readonly List<Exception> _faults = [];

    public ScanWorkStreamIntegrationTests()
    {
        _database = new KillRightDatabase(new KillRightDatabaseOptions { DatabasePath = _databasePath });
        _database.EnsureCreated();
        _database.Open();
        _runtime = new KillrightEngineRuntime(IntegrationPaths.EngineDllPath(), IntegrationPaths.ShippedSettingsPath());

        var settings = ApplicationSettingsLoader.Load(IntegrationPaths.ShippedSettingsPath()).Settings!;
        var esi = new ScanPipelineIntegrationTests.SeededEsiClient();
        esi.Add(Lukas, 95465499, 98000001);
        esi.Add(Tral, 91321792, 98000002);
        _zkill = new GatedHandler(new ScanPipelineIntegrationTests.RouteHandler()
            .On("api/stats/characterID/", ScanPipelineIntegrationTests.StatisticsJson(DateTimeOffset.UtcNow))
            .On("pastSeconds/", "[]"));
        var limiter = new OpenLimiter();
        var referenceData = new SdeReferenceDataStore(_database);

        var pipeline = new ScanPipeline
        {
            IgnoreList = () => [],
            EsiClient = esi,
            ZkillClient = new zKillClient(new HttpClient(_zkill), limiter: limiter),
            RequestLimiter = limiter,
            IdentityResolver = new PilotIdentityResolver(esi, new PilotIdentityCache(_database), new EsiEntityNameCache(_database), 8),
            Store = new ScanStore(_database),
            StatisticsCache = new zKillStatisticsCache(_database),
            ActivityCache = new zKillActivityCache(_database),
            EngineClient = new RustRecentStyleClient(_runtime, new EngineInputReader(_database, referenceData)),
            ReferenceData = referenceData,
            ZkillMaxConcurrency = settings.Network.Zkill.MaxConcurrency,
            QualificationFleetThreshold = settings.QualificationFleetThreshold,
            RecentSkipWindow = settings.RecentRefresh.SkipWindow,
            ApplyRows = (results, context, _) =>
            {
                context.ApplyIfCurrent(() => _gridUpdates.Add(PilotReportRowFactory.FromScan(results, settings.ThreatBands)));
                return Task.CompletedTask;
            }
        };

        var checkpoint = new IdleCheckpointScheduler(TimeSpan.Zero, _database.HasPendingWal, _database.Checkpoint);
        _purge = new KillmailPurgeScheduler(
            new RecentKillmailCache(_database, settings.RecentWindowDays),
            TimeSpan.FromHours(4));
        _intake = new ScanIntake(pipeline.RunAsync, _purge, checkpoint, _faults.Add);
    }

    public void Dispose()
    {
        _intake.Coordinator.CancelCurrent();
        _intake.Coordinator.WaitForIdle(Timeout);
        _purge.WaitForIdle(Timeout);
        _runtime.Dispose();
        _database.Close();
        SqliteConnection.ClearAllPools();

        foreach (var suffix in new[] { string.Empty, "-wal", "-shm" })
            File.Delete(_databasePath + suffix);
    }

    [Fact]
    public async Task CopiedList_FillsTheGridOnceInListOrderWithEngineStyleAndThreat()
    {
        await _intake.Submit($"{Tral}\r\n{Lukas}").WaitAsync(Timeout);

        var rows = Assert.Single(_gridUpdates);
        Assert.Equal([Tral, Lukas], rows.Select(row => row.Pilot));
        Assert.All(rows, row => Assert.NotEqual(UiText.ThreatBandUnk, row.Threat));
        Assert.All(rows, row => Assert.False(row.EngineAnalysisFailed));
        Assert.All(rows, row => Assert.Equal(string.Empty, row.Notes));
        Assert.Empty(_faults);
    }

    [Fact]
    public async Task SecondListCopiedWhileTheFirstScanRuns_OnlyTheSecondReachesTheGrid()
    {
        _zkill.Hold();
        var first = _intake.Submit(Lukas);
        await _zkill.Held.WaitAsync(Timeout);

        _zkill.LetNewRequestsThrough();
        var second = _intake.Submit(Tral);
        await Task.WhenAll(first, second).WaitAsync(Timeout);

        Assert.Equal([Tral], Assert.Single(_gridUpdates).Select(row => row.Pilot));
        Assert.Empty(_faults);
    }

    [Fact]
    public async Task ExitDuringAScan_TheScanAndPurgeStopWithinTheShutdownWaitAndTheEngineDisposes()
    {
        _zkill.Hold();
        var scan = _intake.Submit(Lukas);
        await _zkill.Held.WaitAsync(Timeout);

        _intake.Coordinator.CancelCurrent();

        Assert.True(_intake.Coordinator.WaitForIdle(ShutdownWait));
        Assert.True(_purge.WaitForIdle(ShutdownWait));
        _runtime.Dispose();

        await scan.WaitAsync(Timeout);
        Assert.Contains("missing_runtime", await _runtime.AnalyzePilotsAsync("{}"));
        Assert.Empty(_gridUpdates);
        Assert.Empty(_faults);
    }

    private sealed class GatedHandler(HttpMessageHandler inner) : DelegatingHandler(inner)
    {
        private readonly TaskCompletionSource _held = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private volatile bool _holding;

        public Task Held => _held.Task;

        public void Hold() => _holding = true;

        public void LetNewRequestsThrough() => _holding = false;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (_holding)
            {
                _held.TrySetResult();
                await Task.Delay(System.Threading.Timeout.Infinite, cancellationToken);
            }

            return await base.SendAsync(request, cancellationToken);
        }
    }

    private sealed class OpenLimiter : IRequestStartLimiter
    {
        public long TotalWaitMilliseconds => 0;

        public bool IsPaused => false;

        public void Pause(TimeSpan duration)
        {
        }

        public Task WaitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
