using System;
using System.IO;

using DataAccess.Infrastructure;

using Microsoft.Data.Sqlite;

namespace UnitTests.DataAccess;

/// <summary>
/// A throwaway SQLite database file with the application's real schema, deleted on dispose.
/// Never touches the user's own database.
/// </summary>
public sealed class TempSqliteDatabase : IDisposable
{
    public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"permastead-test-{Guid.NewGuid():N}.db");

    public IDbConnectionFactory Connections { get; }

    public TempSqliteDatabase(bool createSchema = true)
    {
        Connections = new SqliteConnectionFactory($"Data Source={Path}");
        if (createSchema) global::DataAccess.Local.HomesteaderRepository.CreateSchema(Connections);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (File.Exists(Path)) File.Delete(Path);
    }
}
