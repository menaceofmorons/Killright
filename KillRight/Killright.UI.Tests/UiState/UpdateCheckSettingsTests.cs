using System.IO;
using Killright.UI.UiState;
using Xunit;

namespace Killright.UI.Tests.UiState;

public class UpdateCheckSettingsTests
{
    private static string NewStatePath() => Path.Combine(Path.GetTempPath(), $"ui-state-{Guid.NewGuid():N}.json");

    private static UiStateModel Apply(UiStateModel state, UserDefaultSnapshot snapshot) =>
        UserDefaultManager.ApplyTo(state, snapshot, 0, 0, 3000, 2000);

    [Fact]
    public void DefaultIsOnWithNoSkippedVersion()
    {
        var state = new UiStateModel();

        Assert.True(UiStateDefaults.CheckForUpdates);
        Assert.True(state.CheckForUpdates);
        Assert.Null(state.SkippedUpdateVersion);
        Assert.True(new UserDefaultSnapshot().CheckForUpdates);
    }

    [Fact]
    public void UncommittedChangeIsNotStored()
    {
        var path = NewStatePath();
        var store = new UiStateStore(path);

        _ = store.Current with { CheckForUpdates = false };

        Assert.True(store.Current.CheckForUpdates);
        Assert.False(File.Exists(path));
    }

    [Fact]
    public void CommitStoresCheckboxAndFileRoundTripsIt()
    {
        var path = NewStatePath();
        try
        {
            var store = new UiStateStore(path);
            store.Commit(store.Current with { CheckForUpdates = false });

            var loaded = UiStateLoader.LoadOrDefault(path);

            Assert.False(loaded.WasCorrupt);
            Assert.False(loaded.State.CheckForUpdates);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void SkippedVersionIsRecordedSavedAndSurvivesReload()
    {
        var path = NewStatePath();
        try
        {
            var store = new UiStateStore(path);
            store.RecordSkippedUpdateVersion("1.0.0-beta.2");

            Assert.Equal("1.0.0-beta.2", new UiStateStore(path).Current.SkippedUpdateVersion);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void SaveThenResetMineRestoresSavedCheckbox()
    {
        var state = new UiStateModel { CheckForUpdates = false };
        var saved = state with { UserDefault = UserDefaultManager.CaptureFrom(state) };
        var changed = saved with { CheckForUpdates = true };

        var restored = Apply(changed, saved.UserDefault!);

        Assert.False(restored.CheckForUpdates);
    }

    [Fact]
    public void ResetMineLeavesSkippedVersion()
    {
        var state = new UiStateModel { SkippedUpdateVersion = "2.0.0" };
        var restored = Apply(state, new UserDefaultSnapshot());

        Assert.Equal("2.0.0", restored.SkippedUpdateVersion);
    }

    [Fact]
    public void OlderFileLoadsWithDefaultCheckboxAndNoSkippedVersion()
    {
        var path = NewStatePath();
        try
        {
            File.WriteAllText(path, "{ \"version\": 2, \"windowWidth\": 800, \"userDefault\": { \"windowWidth\": 700 } }");

            var store = new UiStateStore(path);

            Assert.False(store.WasCorruptOnLoad);
            Assert.True(store.Current.CheckForUpdates);
            Assert.Null(store.Current.SkippedUpdateVersion);
            Assert.True(store.Current.UserDefault!.CheckForUpdates);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Theory]
    [InlineData("\"\"")]
    [InlineData("\"   \"")]
    [InlineData("null")]
    public void BlankSkippedVersionLoadsAsNone(string json)
    {
        var path = NewStatePath();
        try
        {
            File.WriteAllText(path, $"{{ \"skippedUpdateVersion\": {json} }}");

            var store = new UiStateStore(path);

            Assert.Null(store.Current.SkippedUpdateVersion);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void BlankRecordedVersionCountsAsNone()
    {
        var path = NewStatePath();
        try
        {
            var store = new UiStateStore(path);
            store.RecordSkippedUpdateVersion("  ");

            Assert.Null(store.Current.SkippedUpdateVersion);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
