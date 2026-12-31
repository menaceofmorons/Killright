using Killright.Core.Esi;
using Killright.Core.RateLimiting;
using Killright.Core.zKill;
using Killright.Core.Activity;
using Killright.Core.Models;
using Killright.Core.Style;
using Killright.Shared;
using Killright.Shared.Constants;
using Killright.Shared.Time;
using Killright.Shared.zKill;
using Killright.Shared.Diagnostics;
using Killright.Core.Engine;

namespace Killright.Core.Scan;

public sealed class ScanPipeline
{
    public required Func<IReadOnlyList<IgnoreListEntry>> IgnoreList { get; init; }

    public required IEsiClient EsiClient { get; init; }

    public required IzKillScanClient ZkillClient { get; init; }

    public required IRequestStartLimiter RequestLimiter { get; init; }

    public required PilotIdentityResolver IdentityResolver { get; init; }

    public required IScanStore Store { get; init; }

    public required IzKillStatisticsCache StatisticsCache { get; init; }

    public required IzKillActivityCache ActivityCache { get; init; }

    public required RustRecentStyleClient EngineClient { get; init; }

    public required INpcCorporationReader ReferenceData { get; init; }

    public required int ZkillMaxConcurrency { get; init; }

    public required int QualificationFleetThreshold { get; init; }

    public required TimeSpan RecentSkipWindow { get; init; }

    public required Func<IReadOnlyList<ScanPilotResult>, ScanContext, ScanTimings?, Task> ApplyRows { get; init; }

    public async Task RunAsync(IReadOnlyList<string> pilotNames, ScanTimings? timings, ScanContext context)
    {
        ArgumentNullException.ThrowIfNull(pilotNames);
        ArgumentNullException.ThrowIfNull(context);

        var cancellationToken = context.Token;
        var ignoreList = IgnoreList();
        var esiRequestsAtStart = EsiClient.RequestCount;
        var zKillRequestsAtStart = ZkillClient.RequestCount;
        var budgetWaitAtStart = RequestLimiter.TotalWaitMilliseconds;
        var zKillTimeoutsAtStart = ZkillClient.TimeoutCount;
        var zKillRetriesAtStart = ZkillClient.RetryCount;
        var zKillRateLimitedAtStart = ZkillClient.RateLimitedCount;
        var zKillPausedRejectsAtStart = ZkillClient.PausedRejectCount;
        var writes = new ScanWriteBatch();

        IReadOnlyList<Pilot> pilots;
        PilotNetworkResult[] networkResults;

        IScanSession? session;

        using (timings.Measure(ScanTimings.ScanLevel, "db_session_open"))
        {
            session = TryOpenScanSession();
        }

        try
        {
            IReadOnlyList<Pilot> resolvedPilots;

            using (timings.Measure(ScanTimings.ScanLevel, "identity_stage"))
            {
                resolvedPilots = await IdentityResolver.ResolveAsync(pilotNames, timings, cancellationToken, session, writes);
            }

            cancellationToken.ThrowIfCancellationRequested();

            pilots = ScanPilotSelector.SelectForAnalysis(resolvedPilots, ignoreList);

            if (pilots.Count == 0)
                return;

            IReadOnlyDictionary<long, zKillStatistics> cachedStatistics;
            IReadOnlyDictionary<long, zKillActivity> storedActivities;

            using (timings.Measure(ScanTimings.ScanLevel, "cache_read"))
            {
                var characterIds = pilots
                    .Where(pilot => pilot.CharacterId is not null)
                    .Select(pilot => pilot.CharacterId!.Value)
                    .Distinct()
                    .ToList();

                cachedStatistics = await ReadCachedStatisticsAsync(characterIds, session);
                storedActivities = await ReadStoredActivitiesAsync(characterIds, session);
            }

            cancellationToken.ThrowIfCancellationRequested();

            using (timings.Measure(ScanTimings.ScanLevel, "zkill_stage"))
            {
                networkResults = await BoundedConcurrentRunner.RunAsync(
                    pilots,
                    ZkillMaxConcurrency,
                    (pilot, position, token) => FetchPilotNetworkAsync(pilot, position, cachedStatistics, storedActivities, writes, timings, token),
                    (_, _) => PilotNetworkResult.Failed,
                    cancellationToken);
            }

            cancellationToken.ThrowIfCancellationRequested();

            timings.Add(ScanTimings.ScanLevel, ScanTimings.CounterPrefix + "esi_calls", EsiClient.RequestCount - esiRequestsAtStart);
            timings.Add(ScanTimings.ScanLevel, ScanTimings.CounterPrefix + "zkill_requests", ZkillClient.RequestCount - zKillRequestsAtStart);
            timings.Add(ScanTimings.ScanLevel, ScanTimings.CounterPrefix + "zkill_timeouts", ZkillClient.TimeoutCount - zKillTimeoutsAtStart);
            timings.Add(ScanTimings.ScanLevel, ScanTimings.CounterPrefix + "zkill_retries", ZkillClient.RetryCount - zKillRetriesAtStart);
            timings.Add(ScanTimings.ScanLevel, ScanTimings.CounterPrefix + "zkill_429", ZkillClient.RateLimitedCount - zKillRateLimitedAtStart);
            timings.Add(ScanTimings.ScanLevel, ScanTimings.CounterPrefix + "zkill_paused_rejects", ZkillClient.PausedRejectCount - zKillPausedRejectsAtStart);
            timings.Add(ScanTimings.ScanLevel, ScanTimings.CounterPrefix + "budget_wait_ms", RequestLimiter.TotalWaitMilliseconds - budgetWaitAtStart);

            for (var pilotIndex = 0; pilotIndex < pilots.Count; pilotIndex++)
            {
                if (pilots[pilotIndex].CharacterId is not { } characterId)
                    continue;

                var network = networkResults[pilotIndex];
                var preEngine = ScanActivityResolver.Resolve(
                    characterId,
                    network.Statistics,
                    network.StoredActivity,
                    null,
                    network.NewLastSuccessfulCallUtc,
                    network.PastSecondsRequested,
                    ApplicationClock.UtcNow);

                if (preEngine.Persist && preEngine.Activity is not null)
                    writes.AddActivity(preEngine.Activity);
            }

            cancellationToken.ThrowIfCancellationRequested();

            using (timings.Measure(ScanTimings.ScanLevel, "write_tx", null, "scan"))
            {
                CommitWrites(session, writes, timings, "scan");
            }
        }
        finally
        {
            using (timings.Measure(ScanTimings.ScanLevel, "db_session_close"))
            {
                session?.Dispose();
            }
        }

        var engineCharacterIds = pilots
            .Where(pilot => pilot.CharacterId is not null)
            .Select(pilot => pilot.CharacterId!.Value)
            .Distinct()
            .ToList();

        IReadOnlyList<PilotEngineAnalysisResult> engineResults;

        cancellationToken.ThrowIfCancellationRequested();

        using (timings.Measure(ScanTimings.ScanLevel, "engine_batch"))
        {
            engineResults = await EngineClient.AnalyzePilotsAsync(engineCharacterIds, timings: timings);
        }

        cancellationToken.ThrowIfCancellationRequested();

        var engineByCharacter = new Dictionary<long, PilotEngineAnalysisResult>();

        for (var engineIndex = 0; engineIndex < engineCharacterIds.Count; engineIndex++)
            engineByCharacter[engineCharacterIds[engineIndex]] = engineResults[engineIndex];

        var results = new List<ScanPilotResult>();
        var postEngineWrites = new ScanWriteBatch();

        using (timings.Measure(ScanTimings.ScanLevel, "row_build"))
        {
            for (var pilotIndex = 0; pilotIndex < pilots.Count; pilotIndex++)
            {
                var pilot = pilots[pilotIndex];
                var network = networkResults[pilotIndex];

                zKillActivity? activity = null;
                var recentStyle = StyleClassification.Unknown;
                var recentIsPodder = false;
                int? threatScore = null;
                var statisticsCallFailed = false;
                var recentCallFailed = false;
                string? engineFailureReason = null;
                PilotDerivedActivity? derivedActivity = null;

                if (pilot.CharacterId is { } characterId)
                {
                    var analysisResult = engineByCharacter[characterId];

                    statisticsCallFailed = network.StatisticsFetchedThisScan && network.Statistics is null;
                    recentCallFailed = network.RecentCallFailed;

                    var killmailDerivedActivity = analysisResult.DerivedActivity?.ToActivity(characterId, ApplicationClock.UtcNow);

                    var resolution = ScanActivityResolver.Resolve(
                        characterId,
                        network.Statistics,
                        network.StoredActivity,
                        killmailDerivedActivity,
                        network.NewLastSuccessfulCallUtc,
                        network.PastSecondsRequested,
                        ApplicationClock.UtcNow);

                    activity = resolution.Activity;

                    if (resolution.Persist && activity is not null)
                        postEngineWrites.AddActivity(activity);

                    recentStyle = analysisResult.RecentStyle;
                    recentIsPodder = analysisResult.IsRecentPodder;
                    threatScore = analysisResult.ThreatScore;
                    engineFailureReason = analysisResult.FailureReason;
                    derivedActivity = analysisResult.DerivedActivity;

                    if (engineFailureReason is null)
                    {
                        if (recentCallFailed && killmailDerivedActivity?.HasPublicActivityData != true)
                        {
                            recentStyle = StyleClassification.Unknown;
                            recentIsPodder = false;
                        }

                        if (statisticsCallFailed)
                            threatScore = null;
                    }
                }

                results.Add(new ScanPilotResult
                {
                    Pilot = pilot,
                    Activity = activity,
                    Statistics = network.Statistics,
                    RecentStyle = recentStyle,
                    RecentIsPodder = recentIsPodder,
                    ThreatScore = threatScore,
                    StatisticsCallFailed = statisticsCallFailed,
                    RecentCallFailed = recentCallFailed,
                    EngineFailureReason = engineFailureReason,
                    DerivedActivity = derivedActivity
                });
            }
        }

        if (timings is not null)
            timings.PilotCount = results.Count;

        if (results.Count == 0)
            return;

        cancellationToken.ThrowIfCancellationRequested();

        using (timings.Measure(ScanTimings.ScanLevel, "group_attach_total"))
        {
            await AttachGroupRelationshipsAsync(results, timings);
        }

        IReadOnlySet<long> npcCorporationIds;

        using (timings.Measure(ScanTimings.ScanLevel, "npc_ids"))
        {
            npcCorporationIds = ReferenceData.GetNpcCorporationIds();
        }

        using (timings.Measure(ScanTimings.ScanLevel, "annotate"))
        {
            var counts = SameGroupCounter.Count(results.Select(result => result.Pilot).ToList(), npcCorporationIds);

            for (var resultIndex = 0; resultIndex < results.Count; resultIndex++)
                results[resultIndex] = results[resultIndex] with { SameGroupCounts = counts[resultIndex] };
        }

        cancellationToken.ThrowIfCancellationRequested();

        await ApplyRows(results, context, timings);

        cancellationToken.ThrowIfCancellationRequested();

        using (timings.Measure(ScanTimings.ScanLevel, "write_tx", null, "post_engine"))
        {
            CommitWrites(null, postEngineWrites, timings, "post_engine");
        }
    }

    private sealed record PilotNetworkResult(
        zKillStatistics? Statistics,
        bool StatisticsFetchedThisScan,
        zKillActivity? StoredActivity,
        DateTimeOffset? NewLastSuccessfulCallUtc,
        bool RecentCallFailed,
        int? PastSecondsRequested)
    {
        public static PilotNetworkResult NoCharacter { get; } = new(null, false, null, null, false, null);

        public static PilotNetworkResult Failed { get; } = new(null, true, null, null, true, null);
    }

    private IScanSession? TryOpenScanSession()
    {
        try
        {
            return Store.OpenScanSession();
        }
        catch (Exception exception)
        {
            EngineFailureLog.Record($"scan database session could not be opened: {exception.Message}");
            return null;
        }
    }

    private void CommitWrites(IScanSession? session, ScanWriteBatch batch, ScanTimings? timings, string tag)
    {
        if (batch.IsEmpty)
            return;

        IScanSession? ownedSession = null;

        try
        {
            if (session is null)
            {
                using (timings.Measure(ScanTimings.ScanLevel, "write_open", null, tag))
                {
                    ownedSession = Store.OpenScanSession();
                }
            }

            using (timings.Measure(ScanTimings.ScanLevel, "write_commit", null, tag))
            {
                Store.Commit(
                    session ?? ownedSession!,
                    batch,
                    QualificationFleetThreshold,
                    ApplicationClock.UtcNow,
                    timings,
                    tag);
            }
        }
        catch (Exception exception)
        {
            EngineFailureLog.Record($"scan write transaction failed and was rolled back: {exception.Message}");
        }
        finally
        {
            if (ownedSession is not null)
            {
                using (timings.Measure(ScanTimings.ScanLevel, "write_close", null, tag))
                {
                    ownedSession.Dispose();
                }
            }
        }
    }

    private async Task<IReadOnlyDictionary<long, zKillStatistics>> ReadCachedStatisticsAsync(
        IReadOnlyCollection<long> characterIds,
        IScanSession? session)
    {
        try
        {
            return await StatisticsCache.GetManyAsync(characterIds, CacheDurations.zKillStatistics, session);
        }
        catch (Exception exception)
        {
            EngineFailureLog.Record($"Statistics cache read failed: {exception}");
            return new Dictionary<long, zKillStatistics>();
        }
    }

    private async Task<IReadOnlyDictionary<long, zKillActivity>> ReadStoredActivitiesAsync(
        IReadOnlyCollection<long> characterIds,
        IScanSession? session)
    {
        try
        {
            return await ActivityCache.GetManyAsync(characterIds, session);
        }
        catch (Exception exception)
        {
            EngineFailureLog.Record($"Activity cache read failed: {exception}");
            return new Dictionary<long, zKillActivity>();
        }
    }

    private async Task<PilotNetworkResult> FetchPilotNetworkAsync(
        Pilot pilot,
        int position,
        IReadOnlyDictionary<long, zKillStatistics> cachedStatistics,
        IReadOnlyDictionary<long, zKillActivity> storedActivities,
        ScanWriteBatch writes,
        ScanTimings? timings,
        CancellationToken cancellationToken)
    {
        if (pilot.CharacterId is not { } characterId)
            return PilotNetworkResult.NoCharacter;

        cancellationToken.ThrowIfCancellationRequested();

        var (statistics, statisticsFetchedThisScan) = await LoadzKillStatisticsAsync(characterId, cachedStatistics, writes, timings, cancellationToken);

        storedActivities.TryGetValue(characterId, out var storedActivity);

        RecentRefreshOutcome recentRefresh;

        using (timings.Measure(ScanTimings.PilotLevel, "recent_refresh", characterId))
        {
            recentRefresh = await RecentKillmailRefresher.RefreshAsync(
                ZkillClient,
                characterId,
                position,
                storedActivity,
                statistics,
                statisticsFetchedThisScan,
                writes,
                ApplicationClock.UtcNow,
                RecentSkipWindow,
                timings,
                cancellationToken);
        }

        return new PilotNetworkResult(
            statistics,
            statisticsFetchedThisScan,
            storedActivity,
            recentRefresh.NewLastSuccessfulCallUtc,
            recentRefresh.Failed,
            recentRefresh.PastSecondsRequested);
    }

    private async Task AttachGroupRelationshipsAsync(List<ScanPilotResult> results, ScanTimings? timings = null)
    {
        var scannedCharacterIds = results
            .Where(result => result.Pilot.CharacterId is not null)
            .Select(result => result.Pilot.CharacterId!.Value)
            .Distinct()
            .ToList();

        if (scannedCharacterIds.Count < 2)
            return;

        var groupResult = await EngineClient.AnalyzeGroupAsync(scannedCharacterIds, timings: timings);

        using (timings.Measure(ScanTimings.EngineLevel, "relationship_assign"))
        {
            for (var resultIndex = 0; resultIndex < results.Count; resultIndex++)
            {
                if (results[resultIndex].Pilot.CharacterId is not { } characterId)
                    continue;

                results[resultIndex] = results[resultIndex] with { GroupRelationships = groupResult.ForCharacter(characterId).ToList() };
            }
        }
    }

    private async Task<(zKillStatistics? Statistics, bool FetchedThisScan)> LoadzKillStatisticsAsync(
        long characterId,
        IReadOnlyDictionary<long, zKillStatistics> cachedStatistics,
        ScanWriteBatch writes,
        ScanTimings? timings,
        CancellationToken cancellationToken)
    {
        using var statisticsScope = timings.Measure(ScanTimings.PilotLevel, "zkill_statistics", characterId, "cache_hit");

        if (cachedStatistics.TryGetValue(characterId, out var cached))
            return (cached, false);

        statisticsScope.Tag = "live_fetch";
        var result = await ZkillClient.GetStatisticsAsync(characterId, cancellationToken);

        var statistics = result.Outcome switch
        {
            zKillStatisticsOutcome.Success => result.Statistics,
            zKillStatisticsOutcome.NoHistory => new zKillStatistics { NoHistory = true },
            _ => null
        };

        if (statistics is null)
            return (null, true);

        try
        {
            var style = StyleCodes.ToCode(GeneralStyleClassifier.Classify(statistics).Classification);

            writes.AddStatistics(new PendingStatistics(
                characterId,
                statistics,
                style,
                statistics.NoHistory,
                ApplicationClock.UtcNow));
        }
        catch (Exception exception)
        {
            EngineFailureLog.Record($"Statistics classification failed for character {characterId}: {exception}");
        }

        return (statistics, true);
    }
}
