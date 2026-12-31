using Xunit;

namespace Killright.Integration.Tests;

public sealed class UserAgentTests
{
    [Theory]
    [InlineData("1.0.0", "1.0.0")]
    [InlineData("1.0.0-beta.3", "1.0.0-beta.3")]
    [InlineData("1.0.0-beta.3+0123abc", "1.0.0-beta.3")]
    public void UserAgent_NamesThePlainSemVerVersion(string informationalVersion, string expected)
    {
        var userAgent = ClientIdentity.Build(VersionedAssembly.Create(informationalVersion));

        Assert.Equal($"KillRight/{expected} (+{ClientIdentity.ProjectUrl})", userAgent);

        using var request = new HttpRequestMessage();
        request.Headers.UserAgent.ParseAdd(userAgent);

        Assert.Equal(userAgent, request.Headers.UserAgent.ToString());
    }
}
