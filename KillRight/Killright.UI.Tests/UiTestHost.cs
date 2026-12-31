using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Killright.Core.InfoSheet;
using Killright.Core.Engine;
using Killright.Core.Tests.Engine;
using Killright.Core.Scan;
using Killright.Core.zKill;
using Killright.Shared.zKill;
using Killright.Storage.Database;
using Killright.Storage.Engine;
using Killright.Storage.Identity;
using Killright.Storage.Killmails;
using Killright.Storage.Sde;
using Killright.Storage.zKill;
using Killright.UI.ClipboardMonitoring;
using Killright.UI.Configuration;
using Killright.UI.Diagnostics;
using Killright.UI.Scan;
using Killright.UI.Theme;
using Killright.UI.UiState;
using Killright.UI.ViewModels;
using Xunit;

namespace Killright.UI.Tests;

internal sealed class UiTestHost : IDisposable
{
    private static readonly TimeSpan WaitLimit = TimeSpan.FromSeconds(10);

    private readonly string _root = Path.Combine(Path.GetTempPath(), $"killright-ui-{Guid.NewGuid():N}");
    private readonly Dictionary<PropertyInfo, object?> _previousStatics = new();
    private readonly AppTheme _previousTheme = AppearanceManager.ResolvedTheme;
    private readonly ResourceDictionary[] _previousDictionaries = Application.Current.Resources.MergedDictionaries.ToArray();
    private readonly object[] _previousKeys = Application.Current.Resources.Keys.Cast<object>().ToArray();
    private readonly List<Window> _windows = new();
    private KillRightDatabase? _database;

    private UiTestHost(bool developer, bool timing)
    {
        try
        {
            Directory.CreateDirectory(_root);
            SeedApp(developer, timing);
            AppearanceManager.ApplyTheme(AppTheme.Dark);
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public FakeZkillClient Zkill { get; } = new();

    public string Root => _root;

    public static void Run(Action<UiTestHost> test, bool developer = false, bool timing = false) => Sta.Run(() =>
    {
        using var host = new UiTestHost(developer, timing);
        test(host);
    });

    public T Track<T>(T window)
        where T : Window
    {
        _windows.Add(window);
        return window;
    }

    public MainWindow CreateMainWindow() => Track(new MainWindow());

    public MainWindow ShowMainWindow(params PilotReportRow[] rows)
    {
        var window = CreateMainWindow();
        window.Left = -20000;
        window.Top = -20000;
        window.Width = 1600;
        window.Height = 600;
        window.ShowActivated = false;
        window.Show();
        Field<ClipboardMonitor>(window, "_clipboardMonitor")?.Dispose();
        ((MainWindowViewModel)window.DataContext).Pilots.ReplaceAll(rows);
        window.UpdateLayout();
        Pump(DispatcherPriority.Background);

        return window;
    }

    public static DataGridCell Cell(MainWindow window, PilotReportRow row, DataGridColumn column)
    {
        window.PilotGrid.ScrollIntoView(row, column);
        window.PilotGrid.UpdateLayout();
        var content = column.GetCellContent(row);
        Assert.NotNull(content);

        DependencyObject? current = content;

        while (current is not null and not DataGridCell)
            current = VisualTreeHelper.GetParent(current);

        return Assert.IsType<DataGridCell>(current);
    }

    public static MouseButtonEventArgs Click(UIElement target, MouseButton button, RoutedEvent routedEvent)
    {
        var arguments = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, button) { RoutedEvent = routedEvent };
        target.RaiseEvent(arguments);

        return arguments;
    }

    public static void Press(Window window, Key key)
    {
        var source = PresentationSource.FromVisual(window);
        Assert.NotNull(source);
        window.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source!, Environment.TickCount, key) { RoutedEvent = Keyboard.PreviewKeyDownEvent });
    }

    public static void WithControlKeyDown(Action action) => WithKeysDown(ModifierKeys.Control, action, 0x11, 0xA2);

    public static void WithControlShiftKeysDown(Action action) =>
        WithKeysDown(ModifierKeys.Control | ModifierKeys.Shift, action, 0x11, 0xA2, 0x10, 0xA0);

    private static void WithKeysDown(ModifierKeys expected, Action action, params int[] virtualKeys)
    {
        var previous = new byte[256];
        Assert.True(GetKeyboardState(previous));
        var pressed = (byte[])previous.Clone();

        foreach (var virtualKey in virtualKeys)
            pressed[virtualKey] = 0x80;

        try
        {
            Assert.True(SetKeyboardState(pressed));
            Assert.Equal(expected, Keyboard.Modifiers);
            action();
        }
        finally
        {
            SetKeyboardState(previous);
        }
    }

    public static T? Field<T>(object owner, string name)
        where T : class =>
        (T?)FieldInfoOf(owner, name).GetValue(owner);

    public static void SetField(object owner, string name, object? value) => FieldInfoOf(owner, name).SetValue(owner, value);

    public static void Pump(DispatcherPriority priority = DispatcherPriority.SystemIdle)
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(priority, () => frame.Continue = false);
        Dispatcher.PushFrame(frame);
    }

    public static void WaitFor(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow + WaitLimit;

        while (!condition())
        {
            Assert.True(DateTime.UtcNow < deadline, "the expected state was not reached in time");
            Pump();
            Thread.Sleep(10);
        }
    }

    public static IEnumerable<DependencyObject> LogicalDescendants(DependencyObject root)
    {
        foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
        {
            yield return child;

            foreach (var nested in LogicalDescendants(child))
                yield return nested;
        }
    }

    public void Dispose()
    {
        foreach (var window in Enumerable.Reverse(_windows))
        {
            if (window.IsLoaded || window is MainWindow)
                window.Close();
        }

        foreach (var (property, value) in _previousStatics)
            property.GetSetMethod(nonPublic: true)!.Invoke(null, new[] { value });

        AppearanceManager.ApplyTheme(_previousTheme);
        var resources = Application.Current.Resources;

        foreach (var key in resources.Keys.Cast<object>().Except(_previousKeys).ToArray())
            resources.Remove(key);

        resources.MergedDictionaries.Clear();

        foreach (var dictionary in _previousDictionaries)
            resources.MergedDictionaries.Add(dictionary);

        _database?.Close();

        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }

    private void SeedApp(bool developer, bool timing)
    {
        var settings = ApplicationSettingsLoader.Load(ApplicationSettingsLoader.GetDefaultSettingsPath()).Settings!;
        var database = new KillRightDatabase(new KillRightDatabaseOptions { DatabasePath = Path.Combine(_root, "test.db") });
        database.EnsureCreated();
        _database = database;

        var flag = new DeveloperFlag(_root, _ => developer);
        var reference = new SdeReferenceDataStore(database);
        var recentKillmails = new RecentKillmailCache(database, settings.RecentWindowDays);
        var statistics = new zKillStatisticsCache(database);
        var identities = new PilotIdentityCache(database);
        var engine = new KillrightEngineRuntime(
            "killright_engine.dll",
            ApplicationSettingsLoader.GetDefaultSettingsPath(),
            new FakeNativeLibrary(),
            _ => { });

        Replace(nameof(App.Settings), settings);
        Replace(nameof(App.DeveloperFlag), flag);
        Replace(nameof(App.ScanTiming), new ScanTimingGate(flag, timing, Path.Combine(_root, "timing.csv")));
        Replace(nameof(App.UiState), new UiStateStore(Path.Combine(_root, "ui-state.json")));
        Replace(nameof(App.Database), database);
        Replace(nameof(App.SdeReferenceDataStore), reference);
        Replace(nameof(App.RecentKillmailCache), recentKillmails);
        Replace(nameof(App.zKillStatisticsCache), statistics);
        Replace(nameof(App.PilotIdentityCache), identities);
        Replace(nameof(App.EngineRuntime), engine);
        Replace(nameof(App.EngineInputReader), new EngineInputReader(database, reference));
        Replace(nameof(App.InfoSheetReader), new InfoSheetReader(
            identities,
            statistics,
            reference,
            Zkill,
            new PilotLastKillmailCache(database),
            recentKillmails));
        Replace(nameof(App.PurgeScheduler), new KillmailPurgeScheduler(recentKillmails, settings.Purge.MinimumInterval));
        Replace(nameof(App.IdleCheckpointScheduler), new IdleCheckpointScheduler(
            TimeSpan.FromHours(1),
            database.HasPendingWal,
            database.Checkpoint));
    }

    public void Replace(string name, object value)
    {
        var property = typeof(App).GetProperty(name, BindingFlags.Public | BindingFlags.Static)!;
        _previousStatics.TryAdd(property, property.GetValue(null));
        property.GetSetMethod(nonPublic: true)!.Invoke(null, new[] { value });
    }

    private static FieldInfo FieldInfoOf(object owner, string name)
    {
        var field = owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.True(field is not null, $"{owner.GetType().Name} has no field {name}");

        return field!;
    }

    [DllImport("user32.dll")]
    private static extern bool GetKeyboardState(byte[] state);

    [DllImport("user32.dll")]
    private static extern bool SetKeyboardState(byte[] state);

    internal sealed class FakeZkillClient : IzKillClient
    {
        public long RequestCount { get; private set; }

        public bool Fails { get; set; }

        public Task<zKillLastKillmailResult> GetLastKillmailAsync(long characterId, CancellationToken cancellationToken = default)
        {
            RequestCount++;

            return Task.FromResult(Fails
                ? new zKillLastKillmailResult(zKillLastKillmailOutcome.Failure, null, null)
                : new zKillLastKillmailResult(zKillLastKillmailOutcome.NoHistory, null, null));
        }

        public Task<zKillRecentKillmailResult> GetRecentKillmailsAsync(long characterId, int pastSeconds, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<zKillStatisticsResult> GetStatisticsAsync(long characterId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }
}
