using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Windows;
using Killright.Core.zKill;
using Killright.Core.Scan;
using Killright.Core.RateLimiting;
using Killright.Core.Identity;
using Killright.Core.Esi;
using Killright.Integration.Esi;
using Killright.Integration.RateLimiting;
using Killright.Integration.Sde;
using Killright.Integration.UpdateCheck;
using Killright.Core.UpdateCheck;
using Killright.UI.Shortcuts;
using Killright.Integration.zKill;
using Killright.Shared.Killmails;
using Killright.Shared.Time;
using Killright.Storage.Database;
using Killright.Shared.Diagnostics;
using Killright.Core.Engine;
using Killright.Storage.Engine;
using Killright.Storage.Identity;
using Killright.Storage.Killmails;
using Killright.Storage.Sde;
using Killright.Storage.zKill;
using Killright.UI.Configuration;
using Killright.UI.Diagnostics;
using Killright.Core.InfoSheet;
using Killright.Core.Killmails;
using Killright.UI.Interop;
using Killright.UI.Resources;
using Killright.UI.Scan;
using Killright.UI.Sde;
using Killright.UI.Theme;
using Killright.UI.UiState;
using Killright.UI.UpdateNotice;

namespace Killright.UI;

public partial class App : Application
{
    public static ApplicationSettings Settings { get; private set; } = null!;
    public static DeveloperFlag DeveloperFlag { get; private set; } = null!;
    public static ScanTimingGate ScanTiming { get; private set; } = null!;
    public static UiStateStore UiState { get; private set; } = null!;
    public static IEsiClient EsiClient { get; private set; } = null!;
    public static IgnoreEntryValidator IgnoreEntryValidator { get; private set; } = null!;
    public static zKillClient zKillClient { get; private set; } = null!;
    public static IPilotIdentityCache PilotIdentityCache { get; private set; } = null!;
    public static IEsiEntityNameCache EsiEntityNameCache { get; private set; } = null!;
    public static IRequestStartLimiter zKillRequestLimiter { get; private set; } = null!;
    public static PilotIdentityResolver IdentityResolver { get; private set; } = null!;
    public static IzKillActivityCache zKillActivityCache { get; private set; } = null!;
    public static IRecentKillmailCache RecentKillmailCache { get; private set; } = null!;
    public static IPilotLastKillmailCache PilotLastKillmailCache { get; private set; } = null!;
    public static InfoSheetReader InfoSheetReader { get; private set; } = null!;
    public static IKillmailStore KillmailStore { get; private set; } = null!;
    public static IzKillStatisticsCache zKillStatisticsCache { get; private set; } = null!;
    public static ISdeReferenceDataStore SdeReferenceDataStore { get; private set; } = null!;
    public static RustRecentStyleClient RecentStyleClient { get; private set; } = null!;
    public static IKillrightEngineRuntime EngineRuntime { get; private set; } = null!;
    public static KillRightDatabase Database { get; private set; } = null!;
    public static KillmailPurgeScheduler PurgeScheduler { get; private set; } = null!;
    public static IdleCheckpointScheduler IdleCheckpointScheduler { get; private set; } = null!;
    public static IEngineInputReader EngineInputReader { get; private set; } = null!;
    public static ScanCoordinator? ScanCoordinator { get; set; }
    public static IDatabaseBackupService BackupService { get; private set; } = null!;
    public static bool SkipBackupOnClose { get; set; }

    public static UpdateCheckRunner UpdateCheck { get; private set; } = null!;
    public static UpdateNoticeQueue UpdateNotice { get; private set; } = new(_ => { });

    private static readonly CancellationTokenSource _updateCheckCancellation = new();
    private static IDisposable? _unobservedFailureSubscription;
    private static bool _startupRefused;
    private static readonly TimeSpan ShutdownWaitTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan ShutdownCheckpointTimeout = TimeSpan.FromSeconds(5);

#if RELEASE_BUILD
    private const bool IsReleaseBuild = true;
#else
    private const bool IsReleaseBuild = false;
#endif

    protected override void OnStartup(
        StartupEventArgs e)
    {
        base.OnStartup(e);

        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnAppDomainUnhandledException;
        _unobservedFailureSubscription = BackgroundFailureRecorder.Attach(EngineFailureLog.Record);
        DeveloperFlag = new DeveloperFlag(AppContext.BaseDirectory);

        var settingsPath = ApplicationSettingsLoader.GetDefaultSettingsPath();
        var settingsResult = ApplicationSettingsLoader.Load(settingsPath, EngineFailureLog.Record);

        if (!settingsResult.Succeeded)
        {
            EngineFailureLog.Record($"Startup refused: {settingsResult.Failure}");

            ShowStartupFailure(StartupFailureMessage.ReasonFor(settingsResult));
            Shutdown();
            return;
        }

        Settings = settingsResult.Settings!;
        ScanTiming = new ScanTimingGate(DeveloperFlag, Settings.Timing.Enabled);

        var dllPath = Path.Combine(
            AppContext.BaseDirectory,
            "killright_engine.dll");

        var engineRuntime =
            new KillrightEngineRuntime(
                dllPath,
                settingsPath);

        if (engineRuntime.InitializeFailedOnSettings)
        {
            EngineFailureLog.Record($"Startup refused: the engine rejected the settings file. {engineRuntime.InitializeFailureReason}");

            ShowStartupFailure(StartupFailureReason.EngineSettingsRejected);
            Shutdown();
            return;
        }

        EngineRuntime = engineRuntime;

        Settings.Style.ConfigureGeneralStyle();

        UiState = new UiStateStore();

        if (UiState.WasCorruptOnLoad)
        {
            MessageBox.Show(
                UiText.UiStateCorrupt,
                UiText.MessageAppTitle,
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        AppearanceManager.ApplyTheme(UiState.Current.Theme);
        AppearanceManager.ApplyFontTier(UiState.Current.GridFontTier);
        AppearanceManager.ApplyBackgroundOpacity(UiState.Current.BackgroundOpacityPercent);
        AppearanceManager.ApplyNewPilotColor(UiState.Current.NewPilotColorHex, Settings.HighlightOpacity);

        var databasePath = Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData),
            "KillRight",
            "KillRight.db");

        var database =
            new KillRightDatabase(
                new KillRightDatabaseOptions
                {
                    DatabasePath = databasePath,
                    BusyTimeoutSeconds = Settings.Database.BusyTimeoutSeconds,
                    PageCacheMegabytes = Settings.Database.PageCacheMegabytes
                });

        Database = database;

        var backupFolder = Settings.BackupFolder
            ?? Path.Combine(Path.GetDirectoryName(databasePath)!, KillmailBackupDefaults.DefaultBackupFolderName);

        BackupService =
            new DatabaseBackupService(
                database,
                backupFolder,
                Settings.BackupRotationCount);

        var startupResult = GuardedStartup.Run(
            database,
            BackupService,
            IsReleaseBuild,
            Settings.QualificationFleetThreshold,
            message => EngineFailureLog.Record(message));

        if (startupResult.Outcome == StartupOutcome.DatabaseRefused)
        {
            MessageBox.Show(
                UiText.MessageDatabaseRefused,
                UiText.MessageDatabaseTitle,
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            _startupRefused = true;
            Shutdown();
            return;
        }

        if (startupResult.Schema is { } schemaCheckResult)
        {
            var message = schemaCheckResult.Outcome == SchemaVersionCheckOutcome.RefusedDowngrade
                ? UiText.FormatSchemaNewer(schemaCheckResult.StoredVersion, schemaCheckResult.CurrentVersion)
                : UiText.FormatSchemaNoMigrationPath(schemaCheckResult.StoredVersion, schemaCheckResult.CurrentVersion);

            EngineFailureLog.Record($"Startup refused: {message}");

            MessageBox.Show(
                message,
                UiText.MessageSchemaTitle,
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            _startupRefused = true;
            Shutdown();
            return;
        }

        PilotIdentityCache =
            new PilotIdentityCache(database);
        EsiEntityNameCache =
            new EsiEntityNameCache(database);
        zKillActivityCache =
            new zKillActivityCache(database);
        RecentKillmailCache =
            new RecentKillmailCache(database, Settings.RecentWindowDays, RecordPurgeStatsTiming);
        PilotLastKillmailCache =
            new PilotLastKillmailCache(database);
        KillmailStore =
            new KillmailStore(database, Settings.QualificationFleetThreshold);
        zKillStatisticsCache =
            new zKillStatisticsCache(database);
        SdeReferenceDataStore =
            new SdeReferenceDataStore(database);

        var sdeHttpClient = SdeHttpClientFactory.Create();

        var sdeClient =
            new SdeClient(
                sdeHttpClient,
                new SdeClientOptions
                {
                    ManifestUrl = Settings.Sde.ManifestUrl,
                    DatasetZipUrl = Settings.Sde.DatasetZipUrl
                },
                EngineFailureLog.Record);

        var sdeIngestionService =
            new SdeIngestionService(
                sdeClient,
                SdeReferenceDataStore,
                Settings.Sde.CheckIntervalHours);

        var hasSdeReferenceData = SdeReferenceDataStore.HasReferenceDataAsync().GetAwaiter().GetResult();

        if (!hasSdeReferenceData)
        {
            new SdeFirstRunLoadWindow(sdeIngestionService).ShowDialog();
        }
        else
        {
            _ = BackgroundFailureRecorder.RunAsync(
                () => Task.Run(() => sdeIngestionService.RunCheckWithRetryAsync()),
                "SDE update check",
                EngineFailureLog.Record);
        }

        EngineInputReader =
            new EngineInputReader(
                database,
                SdeReferenceDataStore,
                EngineFailureLog.Record);

        RecentStyleClient =
            new RustRecentStyleClient(
                EngineRuntime,
                EngineInputReader);

        var esiHttpClient =
            new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(EsiClientOptions.RequestTimeoutSeconds)
            };
        EsiClient =
            new EsiClient(
                esiHttpClient,
                log: EngineFailureLog.Record);
        IgnoreEntryValidator = new IgnoreEntryValidator(EsiClient);

        IdentityResolver = CreateIdentityResolver(Settings, EsiClient, PilotIdentityCache, EsiEntityNameCache);

        var zKillHandler =
            new HttpClientHandler
            {
                AutomaticDecompression =
                    DecompressionMethods.GZip
                    | DecompressionMethods.Deflate
            };

        var zKillHttpClient =
            new HttpClient(
                zKillHandler)
            {
                Timeout = Timeout.InfiniteTimeSpan
            };

        var zkillSettings = Settings.Network.Zkill;

        zKillRequestLimiter =
            new RollingWindowRequestBudget(
                zkillSettings.RequestBudget,
                TimeSpan.FromSeconds(zkillSettings.BudgetWindowSeconds));

        zKillClient =
            new zKillClient(
                zKillHttpClient,
                new zKillClientOptions
                {
                    RequestTimeout = TimeSpan.FromSeconds(zkillSettings.RequestTimeoutSeconds),
                    RetryCount = zkillSettings.RetryCount,
                    RateLimitPause = TimeSpan.FromSeconds(zkillSettings.RateLimitPauseSeconds)
                },
                zKillRequestLimiter,
                EngineFailureLog.Record);

        InfoSheetReader =
            new InfoSheetReader(
                PilotIdentityCache,
                zKillStatisticsCache,
                SdeReferenceDataStore,
                zKillClient,
                PilotLastKillmailCache,
                RecentKillmailCache,
                () => ApplicationClock.UtcNow,
                EngineFailureLog.Record);

        IdleCheckpointScheduler =
            new IdleCheckpointScheduler(
                TimeSpan.FromSeconds(Settings.Database.IdleCheckpointSeconds),
                database.HasPendingWal,
                database.Checkpoint,
                logFailure: EngineFailureLog.Record,
                recordCheckpoint: RecordCheckpointTiming);

        PurgeScheduler =
            new KillmailPurgeScheduler(
                RecentKillmailCache,
                Settings.Purge.MinimumInterval,
                logFailure: EngineFailureLog.Record,
                recordPass: RecordPurgePassTiming,
                passStarted: IdleCheckpointScheduler.ActivityStarted,
                passFinished: () => _ = IdleCheckpointScheduler.ActivityFinished());

        var mainWindow = new MainWindow();
        MainWindow = mainWindow;
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        mainWindow.Show();

        _ = BackgroundFailureRecorder.RunAsync(
            () => PurgeScheduler.RunStartupPassAsync(),
            "Startup purge",
            EngineFailureLog.Record);

        UpdateCheck =
            new UpdateCheckRunner(
                new UpdateCheckClient(new HttpClient(), EngineFailureLog.Record),
                AppVersion.Read(typeof(App).Assembly),
                UiState.Current.CheckForUpdates,
                UiState.Current.SkippedUpdateVersion,
                EngineFailureLog.Record);

        UpdateNotice =
            new UpdateNoticeQueue(
                release => mainWindow.Dispatcher.BeginInvoke(() => ShowUpdateNotice(mainWindow, release)));

        UpdateCheck.ReleaseAvailable += UpdateNotice.Offer;

        _ = BackgroundFailureRecorder.RunAsync(
            () => UpdateCheck.Start(_updateCheckCancellation.Token),
            "Update check",
            EngineFailureLog.Record);
    }

    internal static PilotIdentityResolver CreateIdentityResolver(
        ApplicationSettings settings,
        IEsiClient esiClient,
        IPilotIdentityCache identityCache,
        IEsiEntityNameCache nameCache)
    {
        return new PilotIdentityResolver(
            esiClient,
            identityCache,
            nameCache,
            settings.Network.EsiMaxConcurrency,
            () => ApplicationClock.UtcNow.UtcDateTime);
    }

    private static void ShowUpdateNotice(Window owner, ReleaseInfo release)
    {
        if (!owner.IsLoaded)
            return;

        var viewModel = new UpdateNoticeViewModel(release, UiState.RecordSkippedUpdateVersion, OpenInBrowser);

        new UpdateNoticeWindow(viewModel) { Owner = owner }.ShowDialog();
    }

    private static void OpenInBrowser(Uri url)
    {
        BrowserLauncher.Open(url.AbsoluteUri, "the release page");
    }

    private static void ShowStartupFailure(StartupFailureReason reason)
    {
        MessageBox.Show(
            StartupFailureMessage.TextFor(reason),
            StartupFailureMessage.Title,
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }

    private static void RecordPurgePassTiming(string tag, double milliseconds)
    {
        ScanTiming.Record(timings =>
            timings.Record(ScanTimings.ScanLevel, "purge_pass", milliseconds, null, tag));
    }

    private static void RecordPurgeStatsTiming(PurgePassStats stats)
    {
        ScanTiming.Record(timings =>
        {
            timings.Record(ScanTimings.ScanLevel, "purge_candidates", stats.Candidates, null, "purge");
            timings.Record(ScanTimings.ScanLevel, "purge_batches", stats.Batches, null, "purge");
            timings.Record(ScanTimings.ScanLevel, "purge_vacuum", stats.VacuumMilliseconds, null, "purge");
        });
    }

    private static void RecordCheckpointTiming(string tag, double milliseconds)
    {
        ScanTiming.Record(timings =>
            timings.Record(ScanTimings.ScanLevel, "checkpoint", milliseconds, null, tag));
    }

    private static void RunShutdownStep(string step, Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            EngineFailureLog.Record($"Shutdown step '{step}' failed. {ex.Message}");
        }
    }

    protected override void OnExit(
        ExitEventArgs e)
    {
        var workStopped = true;

        _updateCheckCancellation.Cancel();

        try
        {
            RunShutdownStep("wait for running work", () =>
            {
                var deadline = Stopwatch.StartNew();

                ScanCoordinator?.CancelCurrent();

                var scanIdle = ScanCoordinator?.WaitForIdle(ShutdownWaitTimeout) ?? true;
                var purgeIdle = PurgeScheduler?.WaitForIdle(
                    deadline.Elapsed >= ShutdownWaitTimeout ? TimeSpan.Zero : ShutdownWaitTimeout - deadline.Elapsed) ?? true;

                workStopped = scanIdle && purgeIdle;

                if (!workStopped)
                    EngineFailureLog.Record("Shutdown continued while a scan or purge pass was still running.");
            });

            if (ShutdownPolicy.ShouldBackup(_startupRefused, SkipBackupOnClose))
            {
                try
                {
                    BackupService?.BackupAsync().GetAwaiter().GetResult();
                }
                catch (Exception ex)
                {
                    EngineFailureLog.Record($"Backup on close failed; previous backup copy stands. {ex.Message}");
                }
            }

            RunShutdownStep("checkpoint", () =>
            {
                if (!ShutdownPolicy.ShouldCheckpoint(_startupRefused) || Database is null || !Database.IsOpen)
                    return;

                if (!workStopped)
                {
                    EngineFailureLog.Record("Shutdown checkpoint skipped because a scan or purge pass did not stop.");
                    return;
                }

                var startTimestamp = Stopwatch.GetTimestamp();

                if (!Database.Checkpoint(ShutdownCheckpointTimeout))
                {
                    EngineFailureLog.Record("Shutdown checkpoint skipped because the write gate was not released in time.");
                    return;
                }

                RecordCheckpointTiming("shutdown", Stopwatch.GetElapsedTime(startTimestamp).TotalMilliseconds);
            });

            RunShutdownStep("close database", () => Database?.Close());
            RunShutdownStep("dispose engine", () => EngineRuntime?.Dispose());
        }
        finally
        {
            base.OnExit(e);
        }
    }

    private static void OnDispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
    {
        EngineFailureLog.Record($"Unhandled UI-thread exception: {e.Exception}");
        MessageBox.Show(e.Exception.ToString(), UiText.MessageUnexpectedErrorTitle, MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }

    private static void OnAppDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
            EngineFailureLog.Record($"Unhandled fatal exception: {ex}");
    }
}