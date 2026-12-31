using Killright.Core.Identity;
using Killright.Core.Scan;
using Killright.Core.Models;
using Killright.Shared.zKill;
using Killright.Shared;
using Killright.Shared.Killmails;
using Killright.Storage.Database;
using Killright.Core.Engine;
using Killright.Storage.Engine;
using Killright.Storage.Identity;
using Killright.Storage.Scan;
using Killright.Storage.Sde;
using Killright.UI.Diagnostics;
using Xunit;

namespace Killright.UI.Tests.Analysis;

[Collection("RealEngine")]
public sealed class EngineBatchIntegrationTests
{
    private const long Lukas = 95465499;
    private const long Tral = 91321792;

    [Fact]
    public async Task AnalyzePilotsAsync_AgainstTheRealEngine_ReturnsDerivedViewsFromInputsReadByCSharpWhileTheInstanceIsHeld()
    {
        var dllPath = FindEngineDll();

        Assert.True(dllPath is not null, $"killright_engine.dll not found under {EngineTargetDirectory()}; build the engine first (cargo build --manifest-path killright_engine/Cargo.toml).");

        var databasePath = Path.Combine(Path.GetTempPath(), $"engineBatch.{Guid.NewGuid():N}.db");
        var database = new KillRightDatabase(new KillRightDatabaseOptions { DatabasePath = databasePath });
        database.EnsureCreated();
        database.Open();

        var now = DateTimeOffset.UtcNow;
        var batch = new ScanWriteBatch();
        batch.AddIdentity(new PilotIdentityCacheRecord
        {
            InputName = "LUKAS NAARII",
            CharacterId = Lukas,
            CharacterName = "Lukas Naarii",
            VerifyStatus = VerifyStatus.Partial,
            SecurityStatus = 1.5,
            CorporationId = 98000001,
            SecurityStatusAtUtc = now.UtcDateTime,
            CachedAtUtc = now.UtcDateTime
        });
        batch.AddKillmails(0, Lukas,
        [
            new RawKillmail(
                910001, "hash1", now.AddDays(-1), 30000142, null, 999, 587, false, false,
                [new KillmailAttacker(Lukas, 98000001, null, 11567), new KillmailAttacker(Tral, 98000002, null, 17738)]),
            new RawKillmail(
                910002, "hash2", now.AddDays(-2), 30000142, null, 998, 670, true, false,
                [new KillmailAttacker(Lukas, 98000001, null, 11567)])
        ]);

        using (var session = database.OpenScanSession())
            ScanWriter.Commit(session, batch, 11, now);

        var settingsPath = FindFile("KillRight/Killright.UI/config/settings.json")!;

        using var runtime = new KillrightEngineRuntime(dllPath, settingsPath);
        Assert.True(runtime.IsAvailable);

        var reader = new EngineInputReader(database, new SdeReferenceDataStore(database));
        var results = await new RustRecentStyleClient(runtime, reader).AnalyzePilotsAsync([Lukas, Tral]);

        Assert.Equal(2, results.Count);
        Assert.Null(results[0].FailureReason);
        Assert.Null(results[1].FailureReason);
        Assert.True(results[0].DerivedActivity!.HasPublicActivityData);
        Assert.Equal(1, results[0].DerivedActivity!.KillsWeek);
        Assert.Equal(Killright.Shared.zKill.zKillActivityType.Kill, results[0].DerivedActivity!.NewestKillActivityType);
        Assert.Contains(results[1].DerivedActivity!.HasPublicActivityData ? "data" : "none", new[] { "data", "none" });

        var after = new ScanWriteBatch();
        after.AddActivity(new Killright.Shared.zKill.zKillActivity(Lukas, true, 1, 0, now, Killright.Shared.zKill.zKillActivityType.Kill, now));

        using (var session = database.OpenScanSession())
            ScanWriter.Commit(session, after, 11, now);

        var threat = EngineDiagnosticsTables.Threat(await new EngineDiagnosticsClient(runtime, reader).DiagnoseThreatAsync(Lukas));
        Assert.Contains(threat.Rows.Cast<System.Data.DataRow>(), row => (string)row["Component"] == "Score");
        Assert.DoesNotContain(threat.Rows.Cast<System.Data.DataRow>(), row => (string)row["Component"] == "Failure");

        var group = EngineDiagnosticsTables.Group(
            await new EngineDiagnosticsClient(runtime, reader).DiagnoseGroupDetectionAsync([Lukas, Tral]));
        Assert.NotEmpty(group.DirectRelationships.Columns);

        database.Close();
        File.Delete(databasePath);
        Assert.False(File.Exists(databasePath));
    }

    private static string? FindEngineDll()
    {
        var path = Path.Combine(EngineTargetDirectory(), EngineProfileDirectory, "killright_engine.dll");
        return File.Exists(path) ? path : null;
    }

    private static string EngineTargetDirectory()
    {
        var cargoTargetDir = Environment.GetEnvironmentVariable("CARGO_TARGET_DIR");

        if (!string.IsNullOrWhiteSpace(cargoTargetDir))
            return Path.GetFullPath(cargoTargetDir);

        var root = FindDirectory("killright_engine") ?? AppContext.BaseDirectory;
        return Path.Combine(root, "killright_engine", "target");
    }

#if DEBUG
    private const string EngineProfileDirectory = "debug";
#else
    private const string EngineProfileDirectory = "release";
#endif

    private static string? FindDirectory(string name)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, name)))
                return directory.FullName;

            directory = directory.Parent;
        }

        return null;
    }

    private static string? FindFile(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, relativePath);

            if (File.Exists(candidate))
                return candidate;

            directory = directory.Parent;
        }

        return null;
    }
}
