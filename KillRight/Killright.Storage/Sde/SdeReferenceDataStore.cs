using System.Collections.Concurrent;
using Microsoft.Data.Sqlite;
using Killright.Shared.Data;
using Killright.Shared.Sde;
using Killright.Storage.Database;
using Killright.Storage.Diagnostics;

namespace Killright.Storage.Sde;

public sealed class SdeReferenceDataStore : ISdeReferenceDataStore
{
    private const int InsertBatchSize = 2000;

    private readonly KillRightDatabase _database;
    private readonly ConcurrentDictionary<long, string> _typeNames = new();
    private readonly ConcurrentDictionary<long, string> _solarSystemNames = new();
    private IReadOnlyDictionary<long, string>? _factionNames;
    private IReadOnlySet<long>? _npcCorporationIds;

    public SdeReferenceDataStore(KillRightDatabase database)
    {
        _database = database;
    }

    public string? GetTypeName(long typeId)
    {
        if (_typeNames.TryGetValue(typeId, out var cached))
            return cached;

        using var connection = _database.OpenConnection();

        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT name FROM main.sde_types WHERE type_id = {CommandParameters.Bind(command, typeId)} LIMIT 1;";

        var name = command.ExecuteScalar() as string;

        if (name is not null)
            _typeNames[typeId] = name;

        return name;
    }

    public string? GetSolarSystemName(long systemId)
    {
        if (_solarSystemNames.TryGetValue(systemId, out var cached))
            return cached;

        using var connection = _database.OpenConnection();

        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT name FROM main.sde_solar_systems WHERE system_id = {CommandParameters.Bind(command, systemId)} LIMIT 1;";

        var name = command.ExecuteScalar() as string;

        if (name is not null)
            _solarSystemNames[systemId] = name;

        return name;
    }

    public string? GetFactionName(long factionId)
    {
        var names = _factionNames;

        if (names is null)
        {
            try
            {
                using var connection = _database.OpenConnection();

                using var command = connection.CreateCommand();
                command.CommandText = "SELECT faction_id, name FROM main.sde_factions;";

                using var reader = command.ExecuteReader();
                var loaded = new Dictionary<long, string>();

                while (reader.Read())
                {
                    if (!reader.IsDBNull(1))
                        loaded[reader.GetInt64(0)] = reader.GetString(1);
                }

                if (loaded.Count == 0)
                    return null;

                _factionNames = loaded;
                names = loaded;
            }
            catch (Exception exception)
            {
                EngineFailureLog.Record($"SDE faction lookup failed, faction names unavailable: {exception.Message}");
                return null;
            }
        }

        return names.TryGetValue(factionId, out var name) ? name : null;
    }

    public bool IsNpcCorporation(long corporationId)
    {
        using var connection = _database.OpenConnection();

        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT 1 FROM main.sde_npc_corporations WHERE corporation_id = {CommandParameters.Bind(command, corporationId)} LIMIT 1;";

        return command.ExecuteScalar() is not null;
    }

    public IReadOnlySet<long> GetNpcCorporationIds()
    {
        var cached = _npcCorporationIds;

        if (cached is not null)
            return cached;

        try
        {
            using var connection = _database.OpenConnection();

            using var command = connection.CreateCommand();
            command.CommandText = "SELECT corporation_id FROM main.sde_npc_corporations;";

            using var reader = command.ExecuteReader();
            var ids = new HashSet<long>();

            while (reader.Read())
                ids.Add(reader.GetInt64(0));

            if (ids.Count > 0)
                _npcCorporationIds = ids;

            return ids;
        }
        catch (Exception exception)
        {
            EngineFailureLog.Record($"SDE NPC corporation lookup failed, same-group count treating no corporation as NPC: {exception.Message}");
            return new HashSet<long>();
        }
    }

    public bool HasShipClassification()
    {
        using var connection = _database.OpenConnection();

        if (!TypesHaveShipColumn(connection))
            return false;

        using var command = connection.CreateCommand();
        command.CommandText = "SELECT EXISTS (SELECT 1 FROM main.sde_types);";

        return Convert.ToBoolean(command.ExecuteScalar());
    }

    public IReadOnlyList<SdeShip> GetShips()
    {
        using var connection = _database.OpenConnection();

        if (!TypesHaveShipColumn(connection))
            return [];

        using var command = connection.CreateCommand();
        command.CommandText = "SELECT type_id, name FROM main.sde_types WHERE is_ship = 1 ORDER BY name COLLATE NOCASE, type_id;";

        using var reader = command.ExecuteReader();
        var ships = new List<SdeShip>();

        while (reader.Read())
            ships.Add(new SdeShip(reader.GetInt64(0), reader.GetString(1)));

        return ships;
    }

    private static bool TypesHaveShipColumn(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT EXISTS (SELECT 1 FROM pragma_table_info('sde_types', 'main') WHERE name = 'is_ship');";

        return Convert.ToBoolean(command.ExecuteScalar());
    }

    public Task<bool> HasReferenceDataAsync(CancellationToken cancellationToken = default)
    {
        using var connection = _database.OpenConnection();

        using var command = connection.CreateCommand();
        command.CommandText = """
                              SELECT (EXISTS (SELECT 1 FROM main.sde_types)
                                      OR EXISTS (SELECT 1 FROM main.sde_solar_systems)
                                      OR EXISTS (SELECT 1 FROM main.sde_npc_corporations))
                                  AND EXISTS (SELECT 1 FROM main.sde_factions);
                              """;

        return Task.FromResult(Convert.ToBoolean(command.ExecuteScalar()));
    }

    public Task<SdeMetadata> GetMetadataAsync(CancellationToken cancellationToken = default)
    {
        using var connection = _database.OpenConnection();

        using var command = connection.CreateCommand();
        command.CommandText = """
                              SELECT build_number, last_checked_utc, last_updated_utc, last_attempt_utc, last_check_result
                              FROM main.sde_metadata
                              LIMIT 1;
                              """;

        using var reader = command.ExecuteReader();

        if (!reader.Read())
            return Task.FromResult(new SdeMetadata(null, null, null, null, null));

        return Task.FromResult(new SdeMetadata(
            reader.GetNullableInt64(0),
            reader.GetNullableDateTimeOffset(1),
            reader.GetNullableDateTimeOffset(2),
            reader.GetNullableDateTimeOffset(3),
            reader.GetNullableString(4)));
    }

    public Task ReplaceTablesAsync(SdeReplacementData data, CancellationToken cancellationToken = default)
    {
        try
        {
            LoadStagingTables(data);
            SwapIn(data);
        }
        catch
        {
            DropStagingTables();
            throw;
        }

        _typeNames.Clear();
        _solarSystemNames.Clear();
        _npcCorporationIds = null;
        _factionNames = null;

        return Task.CompletedTask;
    }

    private void LoadStagingTables(SdeReplacementData data)
    {
        using var connection = _database.OpenConnection();

        CreateStagingTable(connection, null, "sde_types_staging", "type_id INTEGER NOT NULL PRIMARY KEY, name TEXT NOT NULL, is_ship INTEGER NOT NULL DEFAULT 0 CHECK (is_ship IN (0, 1))");
        InsertTypes(connection, null, "sde_types_staging", data.Types);

        CreateStagingTable(connection, null, "sde_solar_systems_staging", "system_id INTEGER NOT NULL PRIMARY KEY, name TEXT NOT NULL");
        InsertSolarSystems(connection, null, "sde_solar_systems_staging", data.SolarSystems);

        CreateStagingTable(connection, null, "sde_npc_corporations_staging", "corporation_id INTEGER NOT NULL PRIMARY KEY");
        InsertNpcCorporationIds(connection, null, "sde_npc_corporations_staging", data.NpcCorporationIds);

        CreateStagingTable(connection, null, "sde_factions_staging", "faction_id INTEGER NOT NULL PRIMARY KEY, name TEXT");
        InsertFactions(connection, null, "sde_factions_staging", data.Factions ?? []);
    }

    private void DropStagingTables()
    {
        try
        {
            using var connection = _database.OpenConnection();

            foreach (var table in new[] { "sde_types", "sde_solar_systems", "sde_npc_corporations", "sde_factions" })
            {
                using var command = connection.CreateCommand();
                command.CommandText = $"DROP TABLE IF EXISTS main.{table}_staging;";
                command.ExecuteNonQuery();
            }
        }
        catch (Exception exception)
        {
            EngineFailureLog.Record($"SDE staging table cleanup failed: {exception.Message}");
        }
    }

    private void SwapIn(SdeReplacementData data)
    {
        using var scope = _database.BeginWrite();

        var connection = scope.Connection;
        var transaction = scope.Transaction;

        SwapStagingTable(connection, transaction, "sde_types");
        SwapStagingTable(connection, transaction, "sde_solar_systems");
        SwapStagingTable(connection, transaction, "sde_npc_corporations");
        SwapStagingTable(connection, transaction, "sde_factions");

        using (var updateMetadata = connection.CreateCommand())
        {
            updateMetadata.Transaction = transaction;
            var parameters = new CommandParameters(updateMetadata);
            var updatedUtc = parameters.Add(SqlValueFormatter.Date(data.UpdatedUtc));
            updateMetadata.CommandText = $"""
                                UPDATE main.sde_metadata
                                SET build_number = {parameters.Add(data.BuildNumber)},
                                    last_checked_utc = {updatedUtc},
                                    last_updated_utc = {updatedUtc},
                                    last_attempt_utc = {updatedUtc},
                                    last_check_result = 'Replaced';
                                """;
            updateMetadata.ExecuteNonQuery();
        }

        scope.Commit();
    }

    public Task RecordCheckAsync(DateTimeOffset attemptedUtc, string checkResult, bool succeeded, CancellationToken cancellationToken = default)
    {
        using var scope = _database.BeginWrite();

        using var command = scope.Connection.CreateCommand();
        command.Transaction = scope.Transaction;
        var parameters = new CommandParameters(command);
        var attempted = parameters.Add(SqlValueFormatter.Date(attemptedUtc));
        var result = parameters.Add(SqlValueFormatter.String(checkResult));
        command.CommandText = succeeded
            ? $"""
              UPDATE main.sde_metadata
              SET last_checked_utc = {attempted},
                  last_attempt_utc = {attempted},
                  last_check_result = {result};
              """
            : $"""
              UPDATE main.sde_metadata
              SET last_attempt_utc = {attempted},
                  last_check_result = {result};
              """;
        command.ExecuteNonQuery();

        scope.Commit();

        return Task.CompletedTask;
    }

    private static void CreateStagingTable(
        SqliteConnection connection,
        SqliteTransaction? transaction,
        string tableName,
        string columns)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"DROP TABLE IF EXISTS main.{tableName};";
        command.ExecuteNonQuery();

        command.CommandText = $"CREATE TABLE main.{tableName} ({columns}) STRICT;";
        command.ExecuteNonQuery();
    }

    private static void SwapStagingTable(
        SqliteConnection connection,
        SqliteTransaction? transaction,
        string tableName)
    {
        using (var drop = connection.CreateCommand())
        {
            drop.Transaction = transaction;
            drop.CommandText = $"DROP TABLE IF EXISTS main.{tableName};";
            drop.ExecuteNonQuery();
        }

        using (var rename = connection.CreateCommand())
        {
            rename.Transaction = transaction;
            rename.CommandText = $"ALTER TABLE main.{tableName}_staging RENAME TO {tableName};";
            rename.ExecuteNonQuery();
        }
    }

    private static void InsertTypes(
        SqliteConnection connection,
        SqliteTransaction? transaction,
        string tableName,
        IReadOnlyList<SdeType> types)
    {
        for (var offset = 0; offset < types.Count; offset += InsertBatchSize)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;

            var parameters = new CommandParameters(command);
            var values = string.Join(
                ",",
                types.Skip(offset).Take(InsertBatchSize)
                    .Select(row => parameters.Row(SqlValueFormatter.Long(row.TypeId), SqlValueFormatter.String(row.Name), SqlValueFormatter.Long(row.IsShip ? 1 : 0))));

            if (values.Length == 0)
                continue;

            command.CommandText = $"INSERT INTO main.{tableName} (type_id, name, is_ship) VALUES {values};";
            command.ExecuteNonQuery();
        }
    }

    private static void InsertSolarSystems(
        SqliteConnection connection,
        SqliteTransaction? transaction,
        string tableName,
        IReadOnlyList<SdeSolarSystem> solarSystems)
    {
        for (var offset = 0; offset < solarSystems.Count; offset += InsertBatchSize)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;

            var parameters = new CommandParameters(command);
            var values = string.Join(
                ",",
                solarSystems.Skip(offset).Take(InsertBatchSize)
                    .Select(row => parameters.Row(SqlValueFormatter.Long(row.SystemId), SqlValueFormatter.String(row.Name))));

            if (values.Length == 0)
                continue;

            command.CommandText = $"INSERT INTO main.{tableName} (system_id, name) VALUES {values};";
            command.ExecuteNonQuery();
        }
    }

    private static void InsertFactions(
        SqliteConnection connection,
        SqliteTransaction? transaction,
        string tableName,
        IReadOnlyList<SdeFaction> factions)
    {
        for (var offset = 0; offset < factions.Count; offset += InsertBatchSize)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;

            var parameters = new CommandParameters(command);
            var values = string.Join(
                ",",
                factions.Skip(offset).Take(InsertBatchSize)
                    .Select(row => parameters.Row(SqlValueFormatter.Long(row.FactionId), SqlValueFormatter.String(row.Name))));

            if (values.Length == 0)
                continue;

            command.CommandText = $"INSERT INTO main.{tableName} (faction_id, name) VALUES {values};";
            command.ExecuteNonQuery();
        }
    }

    private static void InsertNpcCorporationIds(
        SqliteConnection connection,
        SqliteTransaction? transaction,
        string tableName,
        IReadOnlyList<long> corporationIds)
    {
        for (var offset = 0; offset < corporationIds.Count; offset += InsertBatchSize)
        {
            var values = string.Join(
                ",",
                corporationIds.Skip(offset).Take(InsertBatchSize)
                    .Select(id => $"({id})"));

            if (values.Length == 0)
                continue;

            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = $"INSERT INTO main.{tableName} (corporation_id) VALUES {values};";
            command.ExecuteNonQuery();
        }
    }
}
