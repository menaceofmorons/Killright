using System.IO;
using Killright.UI.UiState;
using Xunit;

namespace Killright.UI.Tests.UiState;

public class BackgroundOpacitySettingsTests
{
    private static string NewStatePath() => Path.Combine(Path.GetTempPath(), $"ui-state-{Guid.NewGuid():N}.json");

    private static UiStateModel Apply(UiStateModel state, UserDefaultSnapshot snapshot) =>
        UserDefaultManager.ApplyTo(state, snapshot, 0, 0, 3000, 2000);

    [Fact]
    public void PreviewedValueIsNotStoredUntilCommit()
    {
        var path = NewStatePath();
        var store = new UiStateStore(path);
        var working = store.Current with { BackgroundOpacityPercent = 40 };

        Assert.Equal(BackgroundOpacityModel.Default, store.Current.BackgroundOpacityPercent);
        Assert.False(File.Exists(path));
        Assert.Equal(40, working.BackgroundOpacityPercent);
    }

    [Fact]
    public void CommitStoresValueAndFileRoundTripsIt()
    {
        var path = NewStatePath();
        try
        {
            var store = new UiStateStore(path);
            store.Commit(store.Current with { BackgroundOpacityPercent = 35 });

            var loaded = UiStateLoader.LoadOrDefault(path);

            Assert.False(loaded.WasCorrupt);
            Assert.Equal(35, loaded.State.BackgroundOpacityPercent);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void SaveThenResetMineRestoresSavedOpacity()
    {
        var state = new UiStateModel { BackgroundOpacityPercent = 55 };
        var saved = state with { UserDefault = UserDefaultManager.CaptureFrom(state) };
        var changed = saved with { BackgroundOpacityPercent = 20 };

        var restored = Apply(changed, saved.UserDefault!);

        Assert.Equal(55, restored.BackgroundOpacityPercent);
    }

    [Fact]
    public void ResetMineClampsOutOfRangeSnapshotValue()
    {
        var snapshot = new UserDefaultSnapshot { BackgroundOpacityPercent = 3 };

        var restored = Apply(new UiStateModel(), snapshot);

        Assert.Equal(BackgroundOpacityModel.Minimum, restored.BackgroundOpacityPercent);
    }

    [Fact]
    public void SystemDefaultIsKeyDefault()
    {
        Assert.Equal(100, BackgroundOpacityModel.Default);
        Assert.Equal(BackgroundOpacityModel.Default, new UiStateModel().BackgroundOpacityPercent);
        Assert.Equal(BackgroundOpacityModel.Default, new UserDefaultSnapshot().BackgroundOpacityPercent);
    }

    [Fact]
    public void OlderFileWithoutOpacityLoadsAtDefault()
    {
        var path = NewStatePath();
        try
        {
            File.WriteAllText(path, "{ \"version\": 2, \"windowWidth\": 800, \"userDefault\": { \"windowWidth\": 700 } }");

            var loaded = UiStateLoader.LoadOrDefault(path);

            Assert.False(loaded.WasCorrupt);
            Assert.Equal(BackgroundOpacityModel.Default, loaded.State.BackgroundOpacityPercent);
            Assert.Equal(BackgroundOpacityModel.Default, loaded.State.UserDefault!.BackgroundOpacityPercent);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void InvalidOpacityTypeReportsCorruptAndUsesDefaults()
    {
        var path = NewStatePath();
        try
        {
            File.WriteAllText(path, "{ \"backgroundOpacityPercent\": \"high\" }");

            var loaded = UiStateLoader.LoadOrDefault(path);

            Assert.True(loaded.WasCorrupt);
            Assert.Equal(BackgroundOpacityModel.Default, loaded.State.BackgroundOpacityPercent);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
