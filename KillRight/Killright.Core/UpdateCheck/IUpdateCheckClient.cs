namespace Killright.Core.UpdateCheck;

public interface IUpdateCheckClient
{
    Task<UpdateCheckResult> GetLatestReleaseAsync(CancellationToken cancellationToken = default);
}

public enum UpdateCheckOutcome
{
    Release,
    NoRelease,
    Failure
}

public sealed record ReleaseInfo(string Version, string Notes, Uri PageUrl);

public sealed record UpdateCheckResult(UpdateCheckOutcome Outcome, ReleaseInfo? Release)
{
    public static UpdateCheckResult Found(ReleaseInfo release) => new(UpdateCheckOutcome.Release, release);

    public static UpdateCheckResult None { get; } = new(UpdateCheckOutcome.NoRelease, null);

    public static UpdateCheckResult Failed { get; } = new(UpdateCheckOutcome.Failure, null);
}
