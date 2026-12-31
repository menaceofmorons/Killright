using Killright.Core.Scan;
using Killright.Shared.Diagnostics;
using Xunit;

namespace Killright.Core.Tests.Scan;

public sealed class ScanIntakeTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly List<string> _steps = [];
    private readonly List<IReadOnlyList<string>> _scans = [];

    [Fact]
    public async Task Submit_PilotList_ScansTheParsedNames()
    {
        var intake = Intake();

        await intake.Submit("  Lukas Naarii \r\nnot_a_name!\r\nT'ral Vsengne\r\nlukas naarii").WaitAsync(Timeout);

        var names = Assert.Single(_scans);
        Assert.Equal(["Lukas Naarii", "T'ral Vsengne"], names);
    }

    [Theory]
    [InlineData("")]
    [InlineData("https://example.invalid/not-a-pilot")]
    public async Task Submit_TextWithNoName_StartsNoScanAndNoPurge(string text)
    {
        var intake = Intake();

        await intake.Submit(text).WaitAsync(Timeout);

        Assert.Empty(_scans);
        Assert.Empty(_steps);
    }

    [Fact]
    public async Task Submit_WithTimings_PassesThemToTheScanAndRecordsTheParse()
    {
        var timings = new ScanTimings();
        ScanTimings? received = null;
        var intake = new ScanIntake(
            (_, scanTimings, _) =>
            {
                received = scanTimings;
                return Task.CompletedTask;
            },
            new FakePurge(_steps),
            new FakeCheckpoint(_steps));

        await intake.Submit("Lukas Naarii", timings).WaitAsync(Timeout);

        Assert.Same(timings, received);
        var path = Path.Combine(Path.GetTempPath(), $"scanIntake.{Guid.NewGuid():N}.csv");

        try
        {
            timings.Flush(path);
            Assert.Contains("clipboard_parse", File.ReadAllText(path), StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task Scan_HoldsOffPurgeAndCheckpointThenRunsThePostScanPass()
    {
        var intake = Intake();

        await intake.Submit("Lukas Naarii").WaitAsync(Timeout);

        Assert.Equal(
            ["purge:started", "checkpoint:started", "scan", "purge:finished", "purge:pass", "checkpoint:finished"],
            _steps);
    }

    [Fact]
    public async Task FailedScan_IsReportedAndStillRunsThePostScanPass()
    {
        var failures = new List<Exception>();
        var intake = new ScanIntake(
            (_, _, _) => throw new InvalidOperationException("scan failed"),
            new FakePurge(_steps),
            new FakeCheckpoint(_steps),
            failures.Add);

        await intake.Submit("Lukas Naarii").WaitAsync(Timeout);

        Assert.IsType<InvalidOperationException>(Assert.Single(failures));
        Assert.Contains("purge:pass", _steps);
        Assert.Contains("checkpoint:finished", _steps);
    }

    [Fact]
    public async Task NewList_CancelsTheRunningScan()
    {
        var firstStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var tokens = new List<CancellationToken>();
        var intake = new ScanIntake(
            async (_, _, context) =>
            {
                tokens.Add(context.Token);

                if (tokens.Count > 1)
                    return;

                firstStarted.SetResult();
                await Task.Delay(System.Threading.Timeout.Infinite, context.Token);
            },
            new FakePurge(_steps),
            new FakeCheckpoint(_steps));

        var first = intake.Submit("Lukas Naarii");
        await firstStarted.Task.WaitAsync(Timeout);
        var second = intake.Submit("T'ral Vsengne");
        await Task.WhenAll(first, second).WaitAsync(Timeout);

        Assert.Equal(2, tokens.Count);
        Assert.False(tokens[1].IsCancellationRequested);
    }

    [Fact]
    public void ApplyIfCurrent_CurrentScan_Applies()
    {
        var applied = 0;
        var context = new ScanContext(1, CancellationToken.None, () => true);

        Assert.True(context.ApplyIfCurrent(() => applied++));
        Assert.Equal(1, applied);
    }

    [Fact]
    public void ApplyIfCurrent_SupersededScan_DoesNotApply()
    {
        var applied = 0;
        var context = new ScanContext(1, CancellationToken.None, () => false);

        Assert.False(context.ApplyIfCurrent(() => applied++));
        Assert.Equal(0, applied);
    }

    [Fact]
    public void Submit_MissingText_IsRejected()
    {
        Assert.Throws<ArgumentNullException>("clipboardText", () => { _ = Intake().Submit(null!); });
    }

    private ScanIntake Intake() => new(
        (names, _, _) =>
        {
            _scans.Add(names);
            _steps.Add("scan");
            return Task.CompletedTask;
        },
        new FakePurge(_steps),
        new FakeCheckpoint(_steps));

    private sealed class FakePurge(List<string> steps) : IPostScanPurge
    {
        public void ScanStarted() => steps.Add("purge:started");

        public void ScanFinished() => steps.Add("purge:finished");

        public Task<bool> RunPostScanPassAsync()
        {
            steps.Add("purge:pass");
            return Task.FromResult(true);
        }
    }

    private sealed class FakeCheckpoint(List<string> steps) : IIdleCheckpoint
    {
        public void ActivityStarted() => steps.Add("checkpoint:started");

        public Task<bool> ActivityFinished()
        {
            steps.Add("checkpoint:finished");
            return Task.FromResult(false);
        }
    }
}
