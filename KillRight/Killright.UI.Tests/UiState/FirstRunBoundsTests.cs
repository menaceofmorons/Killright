using System.IO;
using System.Windows;
using Killright.UI.UiState;
using Xunit;

namespace Killright.UI.Tests.UiState;

public sealed class FirstRunBoundsTests
{
    private static readonly Rect WorkArea = new(100, 50, 1920, 1040);
    private static readonly Rect VirtualScreen = new(0, 0, 2020, 1090);

    [Fact]
    public void WithStartupBounds_NoSavedBounds_IsDefaultSizeCentredOnWorkArea()
    {
        Sta.Run(() =>
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
            var store = new UiStateStore(path);

            var bounds = UiStateDefaults.WithStartupBounds(store.Current, store.IsUsingDefaults, WorkArea, VirtualScreen);

            AssertFirstRunBounds(bounds);
        });
    }

    [Fact]
    public void WithDefaultBounds_AfterTheWindowWasMovedAndResized_GivesTheFirstRunBounds()
    {
        var moved = new UiStateModel { WindowLeft = 5, WindowTop = 6, WindowWidth = 1200, WindowHeight = 900 };

        AssertFirstRunBounds(UiStateDefaults.WithDefaultBounds(moved, WorkArea));
    }

    [Fact]
    public void WithStartupBounds_SavedBounds_AreKept()
    {
        var saved = new UiStateModel { WindowLeft = 5, WindowTop = 6, WindowWidth = 800, WindowHeight = 500 };

        var bounds = UiStateDefaults.WithStartupBounds(saved, false, WorkArea, VirtualScreen);

        Assert.Equal((5d, 6d, 800d, 500d), (bounds.WindowLeft, bounds.WindowTop, bounds.WindowWidth, bounds.WindowHeight));
    }

    private static void AssertFirstRunBounds(UiStateModel bounds) =>
        Assert.Equal((700d, 390d, 720d, 360d), (bounds.WindowLeft, bounds.WindowTop, bounds.WindowWidth, bounds.WindowHeight));
}
