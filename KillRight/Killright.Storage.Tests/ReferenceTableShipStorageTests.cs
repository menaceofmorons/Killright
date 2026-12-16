using Killright.Shared.Sde;
using Killright.Shared.Time;
using Killright.Storage.Database;
using Killright.Storage.Sde;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Killright.Storage.Tests;

public sealed class ReferenceTableShipStorageTests
{
    [Fact]
    public void HasShipClassification_FreshDatabase_IsFalse()
    {
        var (_, store) = CreateStore();

        Assert.False(store.HasShipClassification());
        Assert.Empty(store.GetShips());
    }

    [Fact]
    public void HasShipClassification_TableWithoutClassificationColumn_IsFalseAndShipListEmpty()
    {
        var (database, store) = CreateStore();
        Execute(database, "INSERT INTO main.sde_types (type_id, name) VALUES (587, 'Rifter');");

        Assert.False(store.HasShipClassification());
        Assert.Empty(store.GetShips());
        Assert.Equal("Rifter", store.GetTypeName(587));
    }

    [Fact]
    public async Task HasShipClassification_AfterLoad_IsTrueAndShipListIsAlphabeticalShipsOnly()
    {
        var (_, store) = CreateStore();

        await store.ReplaceTablesAsync(Data(
            new SdeType(11567, "Avatar", IsShip: true),
            new SdeType(587, "Rifter", IsShip: true),
            new SdeType(34, "Tritanium"),
            new SdeType(670, "capsule", IsShip: true)));

        Assert.True(store.HasShipClassification());
        Assert.Equal(
            [new SdeShip(11567, "Avatar"), new SdeShip(670, "capsule"), new SdeShip(587, "Rifter")],
            store.GetShips());
    }

    [Fact]
    public async Task ReplaceTablesAsync_OverTableWithoutClassification_AddsClassificationAndKeepsOtherTables()
    {
        var (database, store) = CreateStore();
        Execute(database, "INSERT INTO main.sde_types (type_id, name) VALUES (587, 'Rifter');");
        Execute(database, "INSERT INTO main.sde_factions (faction_id, name) VALUES (500001, 'Caldari State');");

        await store.ReplaceTablesAsync(Data(new SdeType(587, "Rifter", IsShip: true)));

        Assert.True(store.HasShipClassification());
        Assert.Equal("Rifter", store.GetTypeName(587));
        Assert.Equal("Gallente Federation", store.GetFactionName(500004));
        Assert.Equal("Jita", store.GetSolarSystemName(30000142));
        Assert.True(store.IsNpcCorporation(1000001));
    }

    [Fact]
    public async Task ReplaceTablesAsync_Failure_LeavesPreviousClassifiedTablesReadable()
    {
        var (_, store) = CreateStore();
        await store.ReplaceTablesAsync(Data(new SdeType(587, "Rifter", IsShip: true)));

        await Assert.ThrowsAnyAsync<Exception>(() => store.ReplaceTablesAsync(Data(
            new SdeType(11567, "Avatar", IsShip: true),
            new SdeType(11567, "Avatar Duplicate", IsShip: true))));

        Assert.True(store.HasShipClassification());
        Assert.Equal([new SdeShip(587, "Rifter")], store.GetShips());
    }

    [Fact]
    public async Task ReplaceTablesAsync_FailureOverTableWithoutClassification_LeavesOldTableUntouched()
    {
        var (database, store) = CreateStore();
        Execute(database, "INSERT INTO main.sde_types (type_id, name) VALUES (587, 'Rifter');");

        await Assert.ThrowsAnyAsync<Exception>(() => store.ReplaceTablesAsync(Data(
            new SdeType(1, "A", IsShip: true),
            new SdeType(1, "B", IsShip: true))));

        Assert.False(store.HasShipClassification());
        Assert.Equal("Rifter", store.GetTypeName(587));
    }

    private static SdeReplacementData Data(params SdeType[] types)
    {
        return new SdeReplacementData(
            Types: types,
            SolarSystems: [new SdeSolarSystem(30000142, "Jita")],
            NpcCorporationIds: [1000001],
            BuildNumber: 1,
            UpdatedUtc: ApplicationClock.UtcNow,
            Factions: [new SdeFaction(500004, "Gallente Federation")]);
    }

    private static void Execute(KillRightDatabase database, string sql)
    {
        using var connection = database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static (KillRightDatabase Database, SdeReferenceDataStore Store) CreateStore()
    {
        var path = Path.Combine(Path.GetTempPath(), $"shipClassification.{Guid.NewGuid():N}.db");
        var database = new KillRightDatabase(new KillRightDatabaseOptions { DatabasePath = path });
        database.EnsureCreated();
        return (database, new SdeReferenceDataStore(database));
    }
}
