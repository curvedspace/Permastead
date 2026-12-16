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

    /// <param name="createSchema">Create the baseline schema (version 1).</param>
    /// <param name="migrate">Then apply every schema migration, as a real install does.</param>
    public TempSqliteDatabase(bool createSchema = true, bool migrate = true)
    {
        Connections = new SqliteConnectionFactory($"Data Source={Path}");
        if (!createSchema) return;

        // Same path as a real install: the baseline schema, then every migration.
        global::DataAccess.Local.HomesteaderRepository.CreateSchema(Connections);
        if (migrate) new SqliteSchemaMigrator(Connections, LocalSchemaMigrations.All).Migrate();
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (File.Exists(Path)) File.Delete(Path);
    }
}
