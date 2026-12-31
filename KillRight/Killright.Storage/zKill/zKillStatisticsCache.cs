using Microsoft.Data.Sqlite;
using Killright.Core.zKill;
using Killright.Core.Scan;
using Killright.Shared.zKill;
using Killright.Shared.Data;
using Killright.Shared.Time;
using Killright.Storage.Database;

namespace Killright.Storage.zKill;

public sealed class zKillStatisticsCache : IzKillStatisticsCache
{
    private readonly KillRightDatabase _database;

    public zKillStatisticsCache(KillRightDatabase database)
    {
        _database = database;
    }

    public Task<zKillStatistics?> GetAsync(
        long characterId,
        TimeSpan maximumAge,
        CancellationToken cancellationToken = default)
    {
        using var connection = _database.OpenConnection();

        using var command = connection.CreateCommand();
        command.CommandText = $"""
                              SELECT character_id,
                                     ships_destroyed,
                                     solo_kills,
                                     solo_ratio,
                                     avg_gang_size,
                                     ships_lost,
                                     solo_losses,
                                     general_style,
                                     months_processed,
                                     no_history_marker,
                                     checked_at_utc,
                                     pod_kills,
                                     pod_losses
                              FROM main.zkill_statistics_cache
                              WHERE character_id = {CommandParameters.Bind(command, characterId)}
                              LIMIT 1;
                              """;

        using var reader = command.ExecuteReader();

        if (!reader.Read())
            return Task.FromResult<zKillStatistics?>(null);

        var monthsProcessed = reader.GetNullableBoolean(8);

        if (monthsProcessed != true)
            return Task.FromResult<zKillStatistics?>(null);

        if (reader.GetNullableInt32(12) is null)
            return Task.FromResult<zKillStatistics?>(null);

        var checkedAtUtc = reader.GetUtcDateTimeOffset(10);

        if (ApplicationClock.UtcNow - checkedAtUtc > maximumAge)
            return Task.FromResult<zKillStatistics?>(null);

        var record = new zKillStatisticsCacheRecord
        {
            CharacterId = reader.GetInt64(0),
            ShipsDestroyed = reader.GetInt32(1),
            SoloKills = reader.GetInt32(2),
            SoloRatio = reader.GetDouble(3),
            AvgGangSize = reader.GetDouble(4),
            ShipsLost = reader.GetInt32(5),
            SoloLosses = reader.GetInt32(6),
            GeneralStyle = reader.GetString(7),
            NoHistory = reader.GetBoolean(9),
            CheckedAtUtc = checkedAtUtc,
            PodKills = reader.GetNullableInt32(11) ?? 0,
            PodLosses = reader.GetInt32(12)
        };

        return Task.FromResult<zKillStatistics?>(record.ToStatistics());
    }

    public Task<IReadOnlyDictionary<long, zKillStatistics>> GetManyAsync(
        IReadOnlyCollection<long> characterIds,
        TimeSpan maximumAge,
        IScanSession? session = null,
        CancellationToken cancellationToken = default)
    {
        var results = new Dictionary<long, zKillStatistics>();

        if (characterIds.Count == 0)
            return Task.FromResult<IReadOnlyDictionary<long, zKillStatistics>>(results);

        using var ownedConnection = session is null ? _database.OpenConnection() : null;
        var connection = ((ScanDatabaseSession?)session)?.Connection ?? ownedConnection!;

        foreach (var chunk in characterIds.Distinct().Chunk(500))
        {
            using var command = connection.CreateCommand();
            command.CommandText = $"""
                                  SELECT character_id,
                                         ships_destroyed,
                                         solo_kills,
                                         solo_ratio,
                                         avg_gang_size,
                                         ships_lost,
                                         solo_losses,
                                         general_style,
                                         months_processed,
                                         no_history_marker,
                                         checked_at_utc,
                                         pod_kills,
                                         pod_losses
                                  FROM main.zkill_statistics_cache
                                  WHERE character_id IN ({CommandParameters.BindList(command, chunk)});
                                  """;

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                if (reader.GetNullableBoolean(8) != true)
                    continue;

                if (reader.GetNullableInt32(12) is null)
                    continue;

                var checkedAtUtc = reader.GetUtcDateTimeOffset(10);

                if (ApplicationClock.UtcNow - checkedAtUtc > maximumAge)
                    continue;

                var record = new zKillStatisticsCacheRecord
                {
                    CharacterId = reader.GetInt64(0),
                    ShipsDestroyed = reader.GetInt32(1),
                    SoloKills = reader.GetInt32(2),
                    SoloRatio = reader.GetDouble(3),
                    AvgGangSize = reader.GetDouble(4),
                    ShipsLost = reader.GetInt32(5),
                    SoloLosses = reader.GetInt32(6),
                    GeneralStyle = reader.GetString(7),
                    NoHistory = reader.GetBoolean(9),
                    CheckedAtUtc = checkedAtUtc,
                    PodKills = reader.GetNullableInt32(11) ?? 0,
                    PodLosses = reader.GetInt32(12)
                };

                results[record.CharacterId] = record.ToStatistics();
            }
        }

        return Task.FromResult<IReadOnlyDictionary<long, zKillStatistics>>(results);
    }

    public Task UpsertAsync(
        long characterId,
        zKillStatistics statistics,
        string generalStyle,
        bool noHistory,
        CancellationToken cancellationToken = default)
    {
        var record = zKillStatisticsCacheRecord.FromStatistics(
            characterId,
            statistics,
            generalStyle,
            noHistory,
            ApplicationClock.UtcNow);

        using var scope = _database.BeginWrite();

        using (var deleteCommand = scope.Connection.CreateCommand())
        {
            deleteCommand.Transaction = scope.Transaction;
            deleteCommand.CommandText = $"DELETE FROM main.zkill_statistics_cache WHERE character_id = {CommandParameters.Bind(deleteCommand, record.CharacterId)};";
            deleteCommand.ExecuteNonQuery();
        }

        using var insertCommand = scope.Connection.CreateCommand();
        insertCommand.Transaction = scope.Transaction;
        var parameters = new CommandParameters(insertCommand);
        insertCommand.CommandText = $"""
            INSERT INTO main.zkill_statistics_cache (
                character_id,
                ships_destroyed,
                solo_kills,
                solo_ratio,
                avg_gang_size,
                ships_lost,
                solo_losses,
                general_style,
                months_processed,
                no_history_marker,
                checked_at_utc,
                pod_kills,
                pod_losses
            ) VALUES {parameters.Row(
                SqlValueFormatter.Long(record.CharacterId),
                SqlValueFormatter.Long(record.ShipsDestroyed),
                SqlValueFormatter.Long(record.SoloKills),
                SqlValueFormatter.Double(record.SoloRatio),
                SqlValueFormatter.Double(record.AvgGangSize),
                SqlValueFormatter.Long(record.ShipsLost),
                SqlValueFormatter.Long(record.SoloLosses),
                SqlValueFormatter.String(record.GeneralStyle),
                SqlValueFormatter.Bool(true),
                SqlValueFormatter.Bool(record.NoHistory),
                SqlValueFormatter.Date(record.CheckedAtUtc),
                SqlValueFormatter.Long(record.PodKills),
                SqlValueFormatter.Long(record.PodLosses))};
            """;
        insertCommand.ExecuteNonQuery();

        scope.Commit();

        return Task.CompletedTask;
    }

    public Task ClearNoHistoryMarkerAsync(
        long characterId,
        CancellationToken cancellationToken = default)
    {
        using var scope = _database.BeginWrite();

        using var command = scope.Connection.CreateCommand();
        command.Transaction = scope.Transaction;
        command.CommandText = $"""
            UPDATE main.zkill_statistics_cache
            SET no_history_marker = 0
            WHERE character_id = {CommandParameters.Bind(command, characterId)};
            """;
        command.ExecuteNonQuery();

        scope.Commit();

        return Task.CompletedTask;
    }
}
