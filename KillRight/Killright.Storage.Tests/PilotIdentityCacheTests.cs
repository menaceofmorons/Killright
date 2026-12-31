using Killright.Core.Identity;
using Killright.Core.Models;
using Killright.Shared;
using Killright.Storage.Database;
using Killright.Storage.Identity;
using Xunit;

namespace Killright.Storage.Tests;

public sealed class PilotIdentityCacheTests
{
    [Fact]
    public async Task UpsertAsync_NoMatch_IsCached()
    {
        var (_, cache) = CreateCache();

        var pilot = new Pilot { InputName = "Lukas Naarii", VerifyStatus = VerifyStatus.NoMatch };
        await cache.UpsertAsync(pilot);

        var cached = await cache.GetAsync("Lukas Naarii", TimeSpan.FromHours(24));

        Assert.NotNull(cached);
        Assert.Equal(VerifyStatus.NoMatch, cached!.VerifyStatus);
    }

    [Fact]
    public async Task GetAsync_DifferentInputCasing_ReturnsSameCachedRow()
    {
        var (_, cache) = CreateCache();

        var pilot = new Pilot { InputName = "Lukas Naarii", VerifyStatus = VerifyStatus.NoMatch };
        await cache.UpsertAsync(pilot);

        var cached = await cache.GetAsync("LUKAS NAARII", TimeSpan.FromHours(24));

        Assert.NotNull(cached);
    }

    [Fact]
    public async Task UpsertAsync_DifferentCasingSameCharacter_OverwritesSingleRow()
    {
        var (_, cache) = CreateCache();

        await cache.UpsertAsync(new Pilot { InputName = "Lukas Naarii", VerifyStatus = VerifyStatus.NoMatch });
        await cache.UpsertAsync(new Pilot { InputName = "lukas naarii", VerifyStatus = VerifyStatus.NoMatch });

        var cachedLower = await cache.GetAsync("lukas naarii", TimeSpan.FromHours(24));
        var cachedUpper = await cache.GetAsync("LUKAS NAARII", TimeSpan.FromHours(24));

        Assert.NotNull(cachedLower);
        Assert.NotNull(cachedUpper);
    }

    [Fact]
    public async Task UpsertAsync_CompleteLookup_IsCached()
    {
        var (_, cache) = CreateCache();

        var pilot = new Pilot
        {
            InputName = "T'ral Vsengne",
            CharacterId = 95465499,
            CharacterName = "T'ral Vsengne",
            VerifyStatus = VerifyStatus.Partial,
            Corporation = new Corporation { CorporationId = 98765, Name = "Test Corp" },
            Alliance = new Alliance { AllianceId = 99001, Name = "Test Alliance" },
            AllianceId = 99001
        };
        await cache.UpsertAsync(pilot);

        var cached = await cache.GetAsync("T'ral Vsengne", TimeSpan.FromHours(24));

        Assert.NotNull(cached);
    }

    [Fact]
    public async Task UpsertAsync_MissingCorporation_IsNotCached()
    {
        var (_, cache) = CreateCache();

        var pilot = new Pilot
        {
            InputName = "Lukas Naarii",
            CharacterId = 91321792,
            CharacterName = "Lukas Naarii",
            VerifyStatus = VerifyStatus.Partial
        };
        await cache.UpsertAsync(pilot);

        var cached = await cache.GetAsync("Lukas Naarii", TimeSpan.FromHours(24));

        Assert.Null(cached);
    }

    [Fact]
    public async Task UpsertAsync_AllianceIdKnownButAllianceUnresolved_IsNotCached()
    {
        var (_, cache) = CreateCache();

        var pilot = new Pilot
        {
            InputName = "T'ral Vsengne",
            CharacterId = 95465499,
            CharacterName = "T'ral Vsengne",
            VerifyStatus = VerifyStatus.Partial,
            Corporation = new Corporation { CorporationId = 98765, Name = "Test Corp" },
            AllianceId = 99001
        };
        await cache.UpsertAsync(pilot);

        var cached = await cache.GetAsync("T'ral Vsengne", TimeSpan.FromHours(24));

        Assert.Null(cached);
    }

    [Fact]
    public async Task UpsertAsync_Failed_IsNotCached()
    {
        var (_, cache) = CreateCache();

        var pilot = new Pilot { InputName = "syMptom NZ", VerifyStatus = VerifyStatus.Failed };
        await cache.UpsertAsync(pilot);

        var cached = await cache.GetAsync("syMptom NZ", TimeSpan.FromHours(24));

        Assert.Null(cached);
    }

    [Fact]
    public async Task GetBirthdayAsync_AfterUpsert_ReturnsBirthday()
    {
        var (_, cache) = CreateCache();

        var pilot = new Pilot
        {
            InputName = "T'ral Vsengne",
            CharacterId = 95465499,
            CharacterName = "T'ral Vsengne",
            VerifyStatus = VerifyStatus.Partial,
            Corporation = new Corporation { CorporationId = 98765, Name = "Test Corp" },
            Birthday = new DateOnly(2015, 6, 12)
        };
        await cache.UpsertAsync(pilot);

        var birthday = await cache.GetBirthdayAsync("T'ral Vsengne");

        Assert.Equal(new DateOnly(2015, 6, 12), birthday);
    }

    [Fact]
    public async Task GetBirthdayAsync_RowOlderThanIdentityTtl_StillReturnsBirthday()
    {
        var (_, cache) = CreateCache();

        var pilot = new Pilot
        {
            InputName = "T'ral Vsengne",
            CharacterId = 95465499,
            CharacterName = "T'ral Vsengne",
            VerifyStatus = VerifyStatus.Partial,
            Corporation = new Corporation { CorporationId = 98765, Name = "Test Corp" },
            Birthday = new DateOnly(2015, 6, 12)
        };
        await cache.UpsertAsync(pilot);

        var expiredIdentity = await cache.GetAsync("T'ral Vsengne", TimeSpan.Zero);
        var birthday = await cache.GetBirthdayAsync("T'ral Vsengne");

        Assert.Null(expiredIdentity);
        Assert.Equal(new DateOnly(2015, 6, 12), birthday);
    }

    [Fact]
    public async Task GetBirthdayAsync_NoCachedRow_ReturnsNull()
    {
        var (_, cache) = CreateCache();

        var birthday = await cache.GetBirthdayAsync("Lukas Naarii");

        Assert.Null(birthday);
    }

    [Theory]
    [InlineData("O'Brien''; DROP TABLE pilot_identity_cache; --")]
    [InlineData("x' OR '1'='1")]
    [InlineData("name; SELECT 1")]
    [InlineData("embedded\0nul'); DROP TABLE pilot_identity_cache; --")]
    [InlineData("Robert\"); DELETE FROM esi_entity_name_cache; --")]
    public async Task UpsertAsync_HostileNames_RoundTripUnchanged(string hostileName)
    {
        var (_, cache) = CreateCache();

        await cache.UpsertRecordAsync(BuildRecord(hostileName));

        var record = await cache.GetRecordAsync(hostileName);
        var records = await cache.GetRecordsAsync([hostileName, "no such pilot"]);

        Assert.NotNull(record);
        Assert.Equal(hostileName, record!.CharacterName);
        Assert.Equal(hostileName, record.CorporationName);
        Assert.Single(records);
    }

    [Fact]
    public async Task UpsertRecordAsync_NonFiniteSecurityStatus_FailsTheWriteAndKeepsTheExistingRow()
    {
        var (_, cache) = CreateCache();

        await cache.UpsertRecordAsync(BuildRecord("Lukas Naarii"));

        var bad = BuildRecord("Lukas Naarii", double.NaN);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(async () => await cache.UpsertRecordAsync(bad));

        var record = await cache.GetRecordAsync("Lukas Naarii");

        Assert.NotNull(record);
        Assert.Equal(1.5, record!.SecurityStatus);
    }

    private static PilotIdentityCacheRecord BuildRecord(string name, double securityStatus = 1.5)
    {
        return new PilotIdentityCacheRecord
        {
            InputName = PilotIdentityCacheRecord.NormalizeInputName(name),
            CharacterId = 95465499,
            CharacterName = name,
            VerifyStatus = VerifyStatus.Partial,
            SecurityStatus = securityStatus,
            CorporationId = 98765,
            CorporationName = name,
            CachedAtUtc = DateTime.UtcNow
        };
    }

    private static (KillRightDatabase Database, PilotIdentityCache Cache) CreateCache()
    {
        var path = Path.Combine(Path.GetTempPath(), $"pilotIdentity.{Guid.NewGuid():N}.db");
        var database = new KillRightDatabase(new KillRightDatabaseOptions { DatabasePath = path });
        database.EnsureCreated();
        return (database, new PilotIdentityCache(database));
    }
}
