namespace Killright.Core.zKill;

public interface IzKillScanClient : IzKillClient
{
    long TimeoutCount { get; }

    long RetryCount { get; }

    long RateLimitedCount { get; }

    long PausedRejectCount { get; }
}
