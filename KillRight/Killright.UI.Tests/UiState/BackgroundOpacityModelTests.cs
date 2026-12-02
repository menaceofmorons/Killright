using System.Windows.Media;
using Killright.UI.UiState;
using Xunit;

namespace Killright.UI.Tests.UiState;

public sealed class BackgroundOpacityModelTests
{
    [Theory]
    [InlineData(-5, 10)]
    [InlineData(0, 10)]
    [InlineData(9, 10)]
    [InlineData(10, 10)]
    [InlineData(55, 55)]
    [InlineData(100, 100)]
    [InlineData(250, 100)]
    public void Clamp_KeepsValuesInTheKeyRange(int input, int expected)
    {
        Assert.Equal(expected, BackgroundOpacityModel.Clamp(input));
    }

    [Fact]
    public void Default_IsOneHundredPercent()
    {
        Assert.Equal(100, BackgroundOpacityModel.Default);
        Assert.Equal(BackgroundOpacityModel.Default, BackgroundOpacityModel.Clamp(BackgroundOpacityModel.Default));
    }

    [Fact]
    public void ApplyToBackground_AtDefault_LeavesTheColourUnchanged()
    {
        var opaque = Color.FromArgb(255, 30, 30, 30);

        Assert.Equal(opaque, BackgroundOpacityModel.ApplyToBackground(opaque, BackgroundOpacityModel.Default));
    }

    [Fact]
    public void ApplyToBackground_ScalesOnlyAlpha()
    {
        var result = BackgroundOpacityModel.ApplyToBackground(Color.FromArgb(255, 30, 40, 50), 50);

        Assert.Equal(128, result.A);
        Assert.Equal((30, 40, 50), (result.R, result.G, result.B));
    }

    [Fact]
    public void ApplyToBackground_BelowMinimum_UsesTheMinimum()
    {
        var result = BackgroundOpacityModel.ApplyToBackground(Color.FromArgb(255, 1, 2, 3), 0);

        Assert.Equal(26, result.A);
    }

    [Fact]
    public void ApplyToBackground_DoesNotTouchOtherColours()
    {
        var text = Color.FromArgb(255, 200, 200, 200);
        var tint = Color.FromArgb(80, 10, 20, 30);

        BackgroundOpacityModel.ApplyToBackground(Color.FromArgb(255, 30, 30, 30), 10);

        Assert.Equal(255, text.A);
        Assert.Equal(80, tint.A);
    }
}
