using System.Data;

namespace DataAccess.Infrastructure
{
    /// <summary>One schema change, applied once to bring a database up to <see cref="Version"/>.</summary>
    public sealed record SchemaMigration(int Version, string Description, string Sql);

    /// <summary>
    /// Schema changes for the local SQLite database.
    ///
    /// Version 1 is the schema created by HomesteaderRepository.CreateSchema, which every
    /// database created before versioning already has. To change the schema:
    ///   1. add a migration here with the next version number (2, 3, ...), e.g.
    ///      new(2, "Add Plant.Notes", "ALTER TABLE Plant ADD COLUMN Notes TEXT;"),
    ///   2. do NOT edit CreateSchema: new databases are created at version 1 and then
    ///      migrated forward like everyone else, so all databases follow the same path.
    /// </summary>
    public static class LocalSchemaMigrations
    {
        public const int BaselineVersion = 1;

        public static IReadOnlyList<SchemaMigration> All { get; } = new SchemaMigration[]
        {
            new(2, "Link ToDo to the recurring Event that generated it",
                "ALTER TABLE ToDo ADD COLUMN EventId INTEGER; " +
                "CREATE INDEX IF NOT EXISTS IX_ToDo_EventId ON ToDo(EventId);"),
        };
    }

    /// <summary>
    /// Brings a SQLite database up to date, tracking the applied version in PRAGMA user_version.
    /// </summary>
    public sealed class SqliteSchemaMigrator
    {
        private readonly IDbConnectionFactory _connections;
        private readonly IReadOnlyList<SchemaMigration> _migrations;

        public SqliteSchemaMigrator(IDbConnectionFactory connections, IReadOnlyList<SchemaMigration> migrations)
        {
            var versions = migrations.Select(m => m.Version).ToList();
            if (versions.Any(v => v <= LocalSchemaMigrations.BaselineVersion))
                throw new ArgumentException($"Migration versions must be greater than the baseline ({LocalSchemaMigrations.BaselineVersion}).");
            if (versions.Distinct().Count() != versions.Count)
                throw new ArgumentException("Migration versions must be unique.");

            _connections = connections;
            _migrations = migrations.OrderBy(m => m.Version).ToList();
        }

        public int LatestVersion => _migrations.Count == 0 ? LocalSchemaMigrations.BaselineVersion : _migrations[^1].Version;

        public int GetVersion()
        {
            using var connection = _connections.CreateConnection();
            connection.Open();
            return ReadVersion(connection);
        }

        /// <summary>
        /// Applies every migration newer than the database's version, each in its own transaction.
        /// If one fails it is rolled back, the version stays at the last successful migration,
        /// and the exception is rethrown.
        /// </summary>
        /// <returns>The database's schema version afterwards.</returns>
        public int Migrate()
        {
            using var connection = _connections.CreateConnection();
            connection.Open();

            var version = ReadVersion(connection);
            if (version == 0)
            {
                // Created before schema versioning (or just created by CreateSchema): that is the baseline.
                WriteVersion(connection, null, LocalSchemaMigrations.BaselineVersion);
                version = LocalSchemaMigrations.BaselineVersion;
            }

            foreach (var migration in _migrations.Where(m => m.Version > version))
            {
                using var transaction = connection.BeginTransaction();
                try
                {
                    using (var command = connection.CreateCommand())
                    {
                        command.Transaction = transaction;
                        command.CommandText = migration.Sql;
                        command.ExecuteNonQuery();
                    }

                    WriteVersion(connection, transaction, migration.Version);
                    transaction.Commit();
                    version = migration.Version;

                    Serilog.Log.Information("Applied schema migration {Version}: {Description}", migration.Version, migration.Description);
                }
                catch (Exception e)
                {
                    transaction.Rollback();
                    Serilog.Log.Error(e, "Schema migration {Version} ({Description}) failed; database left at version {Current}",
                        migration.Version, migration.Description, version);
                    throw;
                }
            }

            return version;
        }

        private static int ReadVersion(IDbConnection connection)
        {
            using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA user_version;";
            return Convert.ToInt32(command.ExecuteScalar());
        }

        private static void WriteVersion(IDbConnection connection, IDbTransaction? transaction, int version)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            // PRAGMA values cannot be parameters; version is an int, so this is safe.
            command.CommandText = $"PRAGMA user_version = {version:D};";
            command.ExecuteNonQuery();
        }
    }
}
