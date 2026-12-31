using Microsoft.Data.Sqlite;
using Killright.Core.Scan;
using Killright.Shared.Diagnostics;

namespace Killright.Storage.Database;

public sealed class ScanDatabaseSession : IScanSession
{
    private readonly KillRightDatabase _database;
    private readonly SqliteConnection _connection;

    internal ScanDatabaseSession(KillRightDatabase database, SqliteConnection connection)
    {
        _database = database;
        _connection = connection;
    }

    public SqliteConnection Connection => _connection;

    internal WriteScope BeginWrite(ScanTimings? timings = null, string? tag = null)
    {
        return _database.BeginWrite(_connection, timings, tag);
    }

    public void Dispose()
    {
        _connection.Dispose();
    }
}
