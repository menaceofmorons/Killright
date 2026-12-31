using System.Reflection;
using Killright.Core.UpdateCheck;
using Killright.Integration;
using Killright.UI.Shortcuts;
using Xunit;

namespace Killright.UI.Tests.Shortcuts;

public sealed class VersionTests
{
    [Theory]
    [InlineData(typeof(AppVersion))]
    [InlineData(typeof(ClientIdentity))]
    [InlineData(typeof(UpdateCheckRunner))]
    public void BuiltAssembly_InformationalVersion_HasNoBuildMetadata(Type type)
    {
        var informational = type.Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

        Assert.False(string.IsNullOrWhiteSpace(informational));
        Assert.DoesNotContain('+', informational);
        Assert.True(SemVer.TryParse(informational, out _));
    }
}
