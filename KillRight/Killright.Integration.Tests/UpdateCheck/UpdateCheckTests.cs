using Killright.Core.UpdateCheck;
using Xunit;

namespace Killright.Integration.Tests.UpdateCheck;

public sealed class UpdateCheckTests
{
    [Theory]
    [InlineData("1.0.0", "1.0.0", false)]
    [InlineData("1.0.0", "1.0.1", true)]
    [InlineData("1.0.0", "1.0.0-beta.3", false)]
    [InlineData("1.0.0-beta.3", "1.0.0-beta.3", false)]
    [InlineData("1.0.0-beta.3", "1.0.0-beta.2", false)]
    [InlineData("1.0.0-beta.3", "1.0.0-beta.4", true)]
    [InlineData("1.0.0-beta.3", "1.0.0", true)]
    [InlineData("1.0.0-beta.3+0123abc", "1.0.0-beta.3", false)]
    public async Task RunningBuildVersion_ComparesWithTheReleaseBySemVer(string built, string released, bool newer)
    {
        var running = ClientIdentity.ReadVersion(VersionedAssembly.Create(built));
        var runner = new UpdateCheckRunner(new StubClient(released), running, enabled: true, skippedVersion: null, _ => { });
        var raised = new List<ReleaseInfo>();
        runner.ReleaseAvailable += raised.Add;

        await runner.Start(default);

        Assert.Equal(newer, raised.Count == 1);
    }

    private sealed class StubClient(string version) : IUpdateCheckClient
    {
        private readonly ReleaseInfo _release = new(version, "notes", new Uri("https://github.com/x/y/releases/tag/v1"));

        public Task<UpdateCheckResult> GetLatestReleaseAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(UpdateCheckResult.Found(_release));
    }
}
