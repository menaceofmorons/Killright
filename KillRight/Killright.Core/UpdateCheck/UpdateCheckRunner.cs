namespace Killright.Core.UpdateCheck;

public sealed class UpdateCheckRunner
{
    private readonly IUpdateCheckClient _client;
    private readonly string _runningVersion;
    private readonly bool _enabled;
    private readonly string? _skippedVersion;
    private readonly Action<string> _log;
    private readonly object _gate = new();
    private Task? _run;

    public UpdateCheckRunner(
        IUpdateCheckClient client,
        string runningVersion,
        bool enabled,
        string? skippedVersion,
        Action<string> log)
    {
        _client = client;
        _runningVersion = runningVersion;
        _enabled = enabled;
        _skippedVersion = skippedVersion;
        _log = log;
    }

    public event Action<ReleaseInfo>? ReleaseAvailable;

    public Task Start(CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            return _run ??= _enabled ? Task.Run(() => RunAsync(cancellationToken)) : Task.CompletedTask;
        }
    }

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            var result = await _client.GetLatestReleaseAsync(cancellationToken);

            if (result.Outcome == UpdateCheckOutcome.Release && result.Release is { } release)
                Evaluate(release);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            _log($"Update check failed. {exception.Message}");
        }
    }

    private void Evaluate(ReleaseInfo release)
    {
        if (!SemVer.TryParse(release.Version, out var released))
        {
            _log($"Update check ignored a release with an unparseable version '{release.Version}'.");
            return;
        }

        if (!SemVer.TryParse(_runningVersion, out var running))
        {
            _log($"Update check could not read the running version '{_runningVersion}'.");
            return;
        }

        if (released.CompareTo(running) <= 0)
            return;

        if (SemVer.TryParse(_skippedVersion, out var skipped) && released.CompareTo(skipped) == 0)
            return;

        ReleaseAvailable?.Invoke(release);
    }
}
