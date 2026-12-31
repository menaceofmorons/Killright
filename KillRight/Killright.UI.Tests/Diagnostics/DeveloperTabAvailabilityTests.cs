using System.Windows.Input;
using Killright.UI.Diagnostics;
using Killright.UI.UiState;
using Xunit;

namespace Killright.UI.Tests.Diagnostics;

public sealed class DeveloperTabAvailabilityTests
{
    private static DeveloperFlag Flag(bool present) => new("folder", _ => present);

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    [InlineData(true, true, true)]
    public void IsRevealed_NeedsTheFileAndTheSavedState(bool present, bool saved, bool expected)
    {
        var state = new UiStateModel { DeveloperTabRevealed = saved };

        Assert.Equal(expected, Flag(present).IsRevealed(state));
        Assert.Equal(saved, state.DeveloperTabRevealed);
    }

    [Theory]
    [InlineData(false, ModifierKeys.Control | ModifierKeys.Shift, Key.D, false)]
    [InlineData(true, ModifierKeys.Control | ModifierKeys.Shift, Key.D, true)]
    [InlineData(true, ModifierKeys.Control, Key.D, false)]
    [InlineData(true, ModifierKeys.Control | ModifierKeys.Shift, Key.E, false)]
    public void IsRevealShortcut_OnlyCtrlShiftDWithTheFile(bool present, ModifierKeys modifiers, Key key, bool expected)
    {
        Assert.Equal(expected, Flag(present).IsRevealShortcut(modifiers, key));
    }

    [Fact]
    public void CreateIfPresent_FileAbsent_NeverCreatesTheTabContent()
    {
        var created = 0;

        var content = Flag(false).CreateIfPresent(() => (++created).ToString());

        Assert.Null(content);
        Assert.Equal(0, created);
    }

    [Fact]
    public void CreateIfPresent_FilePresent_CreatesTheTabContent()
    {
        Assert.Equal("view", Flag(true).CreateIfPresent(() => "view"));
    }
}
