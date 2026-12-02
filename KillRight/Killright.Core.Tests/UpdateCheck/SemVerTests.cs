using Killright.Core.UpdateCheck;
using Xunit;

namespace Killright.Core.Tests.UpdateCheck;

public sealed class SemVerTests
{
    [Theory]
    [InlineData("1.0.0-beta.1", "1.0.0-beta.2")]
    [InlineData("1.0.0-beta.2", "1.0.0-beta.10")]
    [InlineData("1.0.0-beta.10", "1.0.0")]
    [InlineData("1.0.0", "1.0.1")]
    [InlineData("1.0.0-alpha", "1.0.0-alpha.1")]
    [InlineData("1.0.0-1", "1.0.0-alpha")]
    [InlineData("1.9.0", "1.10.0")]
    public void Lower_IsOlderThanHigher(string lower, string higher)
    {
        Assert.True(Parse(lower).CompareTo(Parse(higher)) < 0);
        Assert.True(Parse(higher).CompareTo(Parse(lower)) > 0);
    }

    [Fact]
    public void BuildMetadata_IsIgnored()
    {
        Assert.Equal(0, Parse("1.0.0+abc").CompareTo(Parse("1.0.0+def")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("1.0")]
    [InlineData("v1.0.0")]
    [InlineData("1.0.x")]
    [InlineData("1.0.0-")]
    [InlineData("1.0.0-beta..1")]
    [InlineData("nightly")]
    public void Invalid_DoesNotParse(string text)
    {
        Assert.False(SemVer.TryParse(text, out _));
    }

    private static SemVer Parse(string text)
    {
        Assert.True(SemVer.TryParse(text, out var version));
        return version;
    }
}
