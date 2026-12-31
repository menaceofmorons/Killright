using Killright.Storage.Database;
using Killright.Storage.Killmails;
using Killright.UI.Configuration;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Killright.UI.Tests.Configuration;

public sealed class BackupRotationTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"backupRotation.{Guid.NewGuid():N}");
    private readonly KillRightDatabase _database;
    private readonly string _backupFolder;
    private DateTimeOffset _now = new(2026, 10, 9, 10, 0, 0, TimeSpan.Zero);
    private long _nextFactionId = 500001;

    public BackupRotationTests()
    {
        Directory.CreateDirectory(_root);
        _backupFolder = Path.Combine(_root, "Backups");
        _database = new KillRightDatabase(new KillRightDatabaseOptions { DatabasePath = Path.Combine(_root, "KillRight.db") });
        _database.EnsureCreated();
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public async Task BackupAsync_FourthCopyWithShippedSettings_RemovesTheOldestAndKeepsExactlyThree()
    {
        var service = CreateService(ApplicationSettingsLoader.GetDefaultSettingsPath());

        await BackupTimesAsync(service, 3);
        var firstThree = BackupFiles();
        await BackupTimesAsync(service, 1);

        var remaining = BackupFiles();
        Assert.Equal(3, remaining.Length);
        Assert.Equal(firstThree.Take(2), remaining.Skip(1));
        Assert.DoesNotContain(firstThree[2], remaining);
        Assert.Equal(3, Directory.GetFiles(_backupFolder, "*.fingerprint").Length);
        Assert.Empty(Directory.GetFiles(_backupFolder, "*.tmp"));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(4)]
    public async Task BackupAsync_CountReadFromTheSettingsFile_DrivesTheNumberKept(int copiesKept)
    {
        var settingsPath = Path.Combine(_root, "settings.json");
        File.WriteAllText(settingsPath, $"{{ \"backupRotationCount\": {copiesKept} }}");

        await BackupTimesAsync(CreateService(settingsPath), 6);

        Assert.Equal(copiesKept, BackupFiles().Length);
    }

    [Fact]
    public async Task BackupAsync_NextCopyDoesNotComplete_AllThreePreviousCopiesRemain()
    {
        var service = CreateService(ApplicationSettingsLoader.GetDefaultSettingsPath());
        await BackupTimesAsync(service, 3);
        var previous = BackupFiles();

        ChangeDatabase();
        Directory.CreateDirectory(Path.Combine(_backupFolder, $"KillRight-{_now:yyyyMMdd'T'HHmmss'Z'}.db"));

        await Assert.ThrowsAnyAsync<Exception>(() => service.BackupAsync());

        Assert.Equal(previous, BackupFiles());
        Assert.Empty(Directory.GetFiles(_backupFolder, "*.tmp"));
    }

    [Fact]
    public void Load_CountAbsentFromTheSettingsFile_KeepsThree()
    {
        var settingsPath = Path.Combine(_root, "settings.json");
        File.WriteAllText(settingsPath, "{ }");

        Assert.Equal(3, ApplicationSettingsLoader.Load(settingsPath).Settings!.BackupRotationCount);
    }

    private DatabaseBackupService CreateService(string settingsPath)
    {
        var settings = ApplicationSettingsLoader.Load(settingsPath).Settings!;

        return new DatabaseBackupService(_database, _backupFolder, settings.BackupRotationCount, () => _now);
    }

    private async Task BackupTimesAsync(DatabaseBackupService service, int times)
    {
        for (var index = 0; index < times; index++)
        {
            ChangeDatabase();
            await service.BackupAsync();
            _now += TimeSpan.FromSeconds(2);
        }
    }

    private void ChangeDatabase()
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO main.sde_factions (faction_id, name) VALUES ($id, 'Faction');";
        command.Parameters.AddWithValue("$id", _nextFactionId++);
        command.ExecuteNonQuery();
    }

    private string[] BackupFiles()
    {
        return Directory.GetFiles(_backupFolder, "KillRight-*.db")
            .OrderByDescending(Path.GetFileName)
            .ToArray();
    }
}
