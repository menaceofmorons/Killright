using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Killright.Core.zKill;
using Killright.Core.RateLimiting;
using Killright.Integration.RateLimiting;
using Killright.Shared.Killmails;
using Killright.Shared.zKill;

namespace Killright.Integration.zKill;

public sealed class zKillClient : IzKillScanClient
{
    private const string CapsuleShipGroupId = "29";

    private static readonly zKillLastKillmailResult LastKillmailFailure =
        new(zKillLastKillmailOutcome.Failure, null, null);

    private readonly HttpClient _http;
    private readonly zKillClientOptions _options;
    private readonly IRequestStartLimiter? _limiter;
    private readonly Action<string>? _log;
    private long _requestCount;
    private long _timeoutCount;
    private long _retryCount;
    private long _rateLimitedCount;
    private long _pausedRejectCount;

    public zKillClient(
        HttpClient http,
        zKillClientOptions? options = null,
        IRequestStartLimiter? limiter = null,
        Action<string>? log = null)
    {
        _http = http;
        _options = options ?? new zKillClientOptions();
        _limiter = limiter;
        _log = log;
        _http.BaseAddress ??= _options.BaseUri;

        if (!_http.DefaultRequestHeaders.UserAgent.Any())
            _http.DefaultRequestHeaders.UserAgent.ParseAdd(ClientIdentity.UserAgent);

        if (!_http.DefaultRequestHeaders.AcceptEncoding.Any(x => x.Value.Equals("gzip", StringComparison.OrdinalIgnoreCase)))
            _http.DefaultRequestHeaders.AcceptEncoding.Add(new StringWithQualityHeaderValue("gzip"));
    }

    public long RequestCount => Interlocked.Read(ref _requestCount);

    public long TimeoutCount => Interlocked.Read(ref _timeoutCount);

    public long RetryCount => Interlocked.Read(ref _retryCount);

    public long RateLimitedCount => Interlocked.Read(ref _rateLimitedCount);

    public long PausedRejectCount => Interlocked.Read(ref _pausedRejectCount);

    private async Task StartRequestAsync(CancellationToken cancellationToken)
    {
        if (_limiter is not null)
        {
            try
            {
                await _limiter.WaitAsync(cancellationToken);
            }
            catch (ZkillRateLimitedException)
            {
                Interlocked.Increment(ref _pausedRejectCount);
                throw;
            }
        }

        Interlocked.Increment(ref _requestCount);
    }

    private async Task<T> GetWithRetryAsync<T>(
        string uri,
        Func<HttpResponseMessage, CancellationToken, Task<T>> read,
        T failure,
        CancellationToken cancellationToken)
    {
        var attempts = 1 + Math.Max(0, _options.RetryCount);

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await StartRequestAsync(cancellationToken);
            }
            catch (ZkillRateLimitedException)
            {
                LogFailure(uri, "refused during rate-limit pause");
                return failure;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                LogFailure(uri, "request budget wait was cancelled");
                return failure;
            }

            using var attemptCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            attemptCancellation.CancelAfter(_options.RequestTimeout);

            string cause;

            try
            {
                using var response = await _http.GetAsync(uri, attemptCancellation.Token);

                if (response.StatusCode == HttpStatusCode.TooManyRequests)
                {
                    HandleRateLimited(response);
                    return failure;
                }

                if (!response.IsSuccessStatusCode)
                {
                    LogFailure(uri, $"HTTP {(int)response.StatusCode}");
                    return failure;
                }

                return await read(response, attemptCancellation.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                Interlocked.Increment(ref _timeoutCount);
                cause = $"timed out after {_options.RequestTimeout.TotalSeconds:0.###} s";
            }
            catch (Exception exception) when (exception is HttpRequestException or IOException)
            {
                cause = $"connection failure: {exception.Message}";
            }
            catch (Exception exception) when (exception is JsonException or NotSupportedException or InvalidOperationException)
            {
                LogFailure(uri, $"unreadable response: {exception.Message}");
                return failure;
            }

            if (attempt >= attempts)
            {
                LogFailure(uri, cause);
                return failure;
            }

            Interlocked.Increment(ref _retryCount);
        }
    }

    private void LogFailure(string uri, string cause)
    {
        _log?.Invoke($"zKill call {uri} failed: {cause}");
    }

    private void HandleRateLimited(HttpResponseMessage response)
    {
        Interlocked.Increment(ref _rateLimitedCount);

        var pause = ReadRetryAfter(response) ?? _options.RateLimitPause;

        _limiter?.Pause(pause);
        _log?.Invoke($"zKill rate limited (429); paused {(long)Math.Ceiling(pause.TotalSeconds)} s");
    }

    private static TimeSpan? ReadRetryAfter(HttpResponseMessage response)
    {
        var retryAfter = response.Headers.RetryAfter;

        var pause = retryAfter?.Delta
            ?? (retryAfter?.Date is { } date ? date - DateTimeOffset.UtcNow : null);

        return pause is { } value && value > TimeSpan.Zero ? value : null;
    }

    public async Task<zKillRecentKillmailResult> GetRecentKillmailsAsync(
        long characterId,
        int pastSeconds,
        CancellationToken cancellationToken = default)
    {
        var safePastSeconds = Math.Max(1, pastSeconds);
        var failure = new zKillRecentKillmailResult(zKillRecentKillmailOutcome.Failure, []);
        var merged = new List<RawKillmail>();
        var seenIds = new HashSet<long>();

        for (var page = 1; ; page++)
        {
            var pageSuffix = page == 1 ? string.Empty : $"page/{page}/";

            var result = await GetWithRetryAsync(
                $"api/characterID/{characterId}/pastSeconds/{safePastSeconds}/{pageSuffix}",
                ReadRecentKillmailsAsync,
                failure,
                cancellationToken);

            if (result.Outcome == zKillRecentKillmailOutcome.Failure)
                return failure;

            if (result.Outcome == zKillRecentKillmailOutcome.NoHistory)
                return page == 1 ? result : failure;

            var added = 0;

            foreach (var killmail in result.RawKillmails)
            {
                if (seenIds.Add(killmail.KillmailId))
                {
                    merged.Add(killmail);
                    added++;
                }
            }

            if (added == 0)
                return new zKillRecentKillmailResult(zKillRecentKillmailOutcome.Success, merged);
        }
    }

    private static async Task<zKillRecentKillmailResult> ReadRecentKillmailsAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        if ((int)response.StatusCode == 204)
            return new zKillRecentKillmailResult(zKillRecentKillmailOutcome.Success, []);

        if (!response.IsSuccessStatusCode)
            return new zKillRecentKillmailResult(zKillRecentKillmailOutcome.Failure, []);

        var json = await response.Content.ReadAsStringAsync(cancellationToken);

        if (IsNoHistoryResponse(json))
            return new zKillRecentKillmailResult(zKillRecentKillmailOutcome.NoHistory, []);

        var payload = JsonSerializer.Deserialize<List<zKillRecentKillmailDto>>(json) ?? [];
        var rawKillmails = BuildRawKillmails(payload);

        return new zKillRecentKillmailResult(zKillRecentKillmailOutcome.Success, rawKillmails);
    }

    public async Task<zKillStatisticsResult> GetStatisticsAsync(
        long characterId,
        CancellationToken cancellationToken = default)
    {
        return await GetWithRetryAsync(
            $"api/stats/characterID/{characterId}/kills/",
            ReadStatisticsAsync,
            new zKillStatisticsResult(zKillStatisticsOutcome.Failure, null),
            cancellationToken);
    }

    private static async Task<zKillStatisticsResult> ReadStatisticsAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        if (!response.IsSuccessStatusCode)
            return new zKillStatisticsResult(zKillStatisticsOutcome.Failure, null);

        var json = await response.Content.ReadAsStringAsync(cancellationToken);

        if (IsNoHistoryResponse(json))
            return new zKillStatisticsResult(zKillStatisticsOutcome.NoHistory, null);

        var statistics = JsonSerializer.Deserialize<zKillStatistics>(json);

        if (statistics is null)
            return new zKillStatisticsResult(zKillStatisticsOutcome.Failure, null);

        if (statistics.groups is not null && statistics.groups.Values.Any(group => group is null))
            throw new JsonException("statistics contain a null group");

        statistics.podKills = ExtractPodKills(statistics);
        statistics.podLosses = ExtractPodLosses(statistics);

        return new zKillStatisticsResult(zKillStatisticsOutcome.Success, statistics);
    }

    public async Task<zKillLastKillmailResult> GetLastKillmailAsync(
        long characterId,
        CancellationToken cancellationToken = default)
    {
        return await GetWithRetryAsync(
            $"api/characterID/{characterId}/",
            (response, token) => ReadLastKillmailAsync(response, characterId, token),
            LastKillmailFailure,
            cancellationToken);
    }

    private static async Task<zKillLastKillmailResult> ReadLastKillmailAsync(
        HttpResponseMessage response,
        long characterId,
        CancellationToken cancellationToken)
    {
        if ((int)response.StatusCode == 204)
            return new zKillLastKillmailResult(zKillLastKillmailOutcome.Success, null, null);

        if (!response.IsSuccessStatusCode)
            return LastKillmailFailure;

        var json = await response.Content.ReadAsStringAsync(cancellationToken);

        if (IsNoHistoryResponse(json))
            return new zKillLastKillmailResult(zKillLastKillmailOutcome.NoHistory, null, null);

        var payload = JsonSerializer.Deserialize<List<zKillRecentKillmailDto>>(json) ?? [];

        var killmail = BuildRawKillmails(payload)
            .FirstOrDefault(candidate => !KillmailQualification.IsPodKill(candidate.VictimShipTypeId));

        if (killmail is null)
            return new zKillLastKillmailResult(zKillLastKillmailOutcome.Success, null, null);

        var activityType = killmail.VictimCharacterId == characterId
            ? zKillActivityType.Loss
            : zKillActivityType.Kill;

        return new zKillLastKillmailResult(zKillLastKillmailOutcome.Success, killmail, activityType);
    }

    private static int ExtractPodKills(zKillStatistics statistics)
    {
        return statistics.groups is not null && statistics.groups.TryGetValue(CapsuleShipGroupId, out var group)
            ? group.shipsDestroyed
            : 0;
    }

    private static int ExtractPodLosses(zKillStatistics statistics)
    {
        return statistics.groups is not null && statistics.groups.TryGetValue(CapsuleShipGroupId, out var group)
            ? group.shipsLost
            : 0;
    }

    private static bool IsNoHistoryResponse(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);

            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("error", out var errorProperty)
                && errorProperty.ValueKind == JsonValueKind.String
                && errorProperty.GetString() == "Invalid type or id";
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static IReadOnlyList<RawKillmail> BuildRawKillmails(
        List<zKillRecentKillmailDto> payload)
    {
        var raw = new List<RawKillmail>();

        foreach (var killmail in payload)
        {
            if (killmail is not { victim: not null, attackers: not null, zkb: not null }
                || killmail.attackers.Any(attacker => attacker is null))
            {
                throw new JsonException("killmail is missing victim, attackers or zkb");
            }

            var attackers = killmail.attackers
                .Select(attacker => new KillmailAttacker(
                    attacker.character_id,
                    attacker.corporation_id,
                    attacker.alliance_id,
                    attacker.ship_type_id,
                    attacker.weapon_type_id))
                .ToList();

            raw.Add(new RawKillmail(
                killmail.killmail_id,
                killmail.zkb.hash,
                killmail.killmail_time,
                killmail.solar_system_id,
                killmail.zkb.locationID,
                killmail.victim.character_id,
                killmail.victim.ship_type_id,
                killmail.zkb.solo,
                killmail.zkb.npc,
                attackers));
        }

        return raw;
    }

    private sealed class zKillRecentKillmailDto
    {
        public long killmail_id { get; set; }
        public DateTimeOffset killmail_time { get; set; }
        public long solar_system_id { get; set; }
        public zKillVictimDto victim { get; set; } = new();
        public List<zKillAttackerDto> attackers { get; set; } = [];
        public zKillMetadataDto zkb { get; set; } = new();
    }

    private sealed class zKillVictimDto
    {
        public long? character_id { get; set; }
        public long? ship_type_id { get; set; }
    }

    private sealed class zKillAttackerDto
    {
        public long? character_id { get; set; }
        public long? corporation_id { get; set; }
        public long? alliance_id { get; set; }
        public long? ship_type_id { get; set; }
        public long? weapon_type_id { get; set; }
    }

    private sealed class zKillMetadataDto
    {
        public string? hash { get; set; }
        public long? locationID { get; set; }
        public bool solo { get; set; }
        public bool npc { get; set; }
    }
}
