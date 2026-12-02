using Killright.Core.UpdateCheck;
using Xunit;

namespace Killright.Core.Tests.UpdateCheck;

public sealed class UpdateCheckRunnerTests
{
    private static readonly Uri Page = new("https://github.com/x/y/releases/tag/v1");

    [Fact]
    public async Task NewerRelease_RaisesEvent()
    {
        var (runner, client, raised, _) = Create("1.0.0-beta.1", Found("1.0.0-beta.2"));

        await runner.Start(default);

        Assert.Equal("1.0.0-beta.2", Assert.Single(raised).Version);
        Assert.Equal(1, client.Calls);
    }

    [Fact]
    public async Task BetaReleaseIsNewerThanAlphaBuild_RaisesEvent()
    {
        var (runner, _, raised, _) = Create("1.0.0-alpha.1", Found("1.0.0-beta.1"));

        await runner.Start(default);

        Assert.Equal("1.0.0-beta.1", Assert.Single(raised).Version);
    }

    [Theory]
    [InlineData("1.0.0")]
    [InlineData("0.9.0")]
    [InlineData("1.0.0-beta.1")]
    public async Task SameOrOlder_RaisesNothing(string released)
    {
        var (runner, _, raised, _) = Create("1.0.0", Found(released));

        await runner.Start(default);

        Assert.Empty(raised);
    }

    [Fact]
    public async Task SkippedVersion_RaisesNothing_LaterVersionRaises()
    {
        var (skippedRunner, _, skippedRaised, _) = Create("1.0.0", Found("1.1.0"), skipped: "1.1.0");
        var (laterRunner, _, laterRaised, _) = Create("1.0.0", Found("1.2.0"), skipped: "1.1.0");

        await skippedRunner.Start(default);
        await laterRunner.Start(default);

        Assert.Empty(skippedRaised);
        Assert.Single(laterRaised);
    }

    [Fact]
    public async Task UnparseableTag_LogsAndRaisesNothing()
    {
        var (runner, _, raised, log) = Create("1.0.0", Found("nightly"));

        await runner.Start(default);

        Assert.Empty(raised);
        Assert.Single(log);
    }

    [Fact]
    public async Task Disabled_NeverCallsClient()
    {
        var (runner, client, raised, _) = Create("1.0.0", Found("2.0.0"), enabled: false);

        await runner.Start(default);

        Assert.Equal(0, client.Calls);
        Assert.Empty(raised);
    }

    [Fact]
    public async Task SecondStart_MakesNoSecondRequest()
    {
        var (runner, client, raised, _) = Create("1.0.0", Found("2.0.0"));

        await runner.Start(default);
        await runner.Start(default);

        Assert.Equal(1, client.Calls);
        Assert.Single(raised);
    }

    [Fact]
    public async Task ClientFailureOutcome_RaisesNothingAndIsNotRetried()
    {
        var (runner, client, raised, _) = Create("1.0.0", UpdateCheckResult.Failed);

        await runner.Start(default);
        await runner.Start(default);

        Assert.Empty(raised);
        Assert.Equal(1, client.Calls);
    }

    [Fact]
    public async Task ThrowingClient_LogsOnce()
    {
        var client = new StubClient { Throw = new InvalidOperationException("boom") };
        var (runner, _, raised, log) = Create("1.0.0", client);

        await runner.Start(default);
        await runner.Start(default);

        Assert.Empty(raised);
        Assert.Single(log);
    }

    [Fact]
    public async Task Start_ReturnsWhileClientIsPending()
    {
        var gate = new TaskCompletionSource<UpdateCheckResult>();
        var client = new StubClient { Pending = gate.Task };
        var (runner, _, raised, _) = Create("1.0.0", client);

        var task = runner.Start(default);

        Assert.False(task.IsCompleted);

        gate.SetResult(Found("2.0.0"));
        await task;

        Assert.Single(raised);
    }

    [Fact]
    public async Task Cancellation_EndsCleanlyWithoutLog()
    {
        var client = new StubClient { Pending = new TaskCompletionSource<UpdateCheckResult>().Task, HonourToken = true };
        var (runner, _, raised, log) = Create("1.0.0", client);
        using var cancellation = new CancellationTokenSource();

        var task = runner.Start(cancellation.Token);
        cancellation.Cancel();
        await task;

        Assert.Empty(raised);
        Assert.Empty(log);
    }

    private static UpdateCheckResult Found(string version) => UpdateCheckResult.Found(new ReleaseInfo(version, "notes", Page));

    private static (UpdateCheckRunner Runner, StubClient Client, List<ReleaseInfo> Raised, List<string> Log) Create(
        string running, UpdateCheckResult result, bool enabled = true, string? skipped = null)
        => Create(running, new StubClient { Result = result }, enabled, skipped);

    private static (UpdateCheckRunner Runner, StubClient Client, List<ReleaseInfo> Raised, List<string> Log) Create(
        string running, StubClient client, bool enabled = true, string? skipped = null)
    {
        var raised = new List<ReleaseInfo>();
        var log = new List<string>();
        var runner = new UpdateCheckRunner(client, running, enabled, skipped, log.Add);
        runner.ReleaseAvailable += raised.Add;
        return (runner, client, raised, log);
    }

    private sealed class StubClient : IUpdateCheckClient
    {
        public UpdateCheckResult Result { get; init; } = UpdateCheckResult.None;

        public Exception? Throw { get; init; }

        public Task<UpdateCheckResult>? Pending { get; init; }

        public bool HonourToken { get; init; }

        public int Calls { get; private set; }

        public async Task<UpdateCheckResult> GetLatestReleaseAsync(CancellationToken cancellationToken = default)
        {
            Calls++;

            if (Throw is not null)
                throw Throw;

            if (Pending is not null)
                return HonourToken ? await Pending.WaitAsync(cancellationToken) : await Pending;

            return Result;
        }
    }
}
