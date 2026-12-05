using System.Data;

using Microsoft.Data.Sqlite;

using Npgsql;

namespace DataAccess.Infrastructure
{
    /// <summary>
    /// Creates database connections. Repositories depend on this instead of a concrete
    /// provider, so one repository implementation serves both SQLite (local mode) and
    /// PostgreSQL (server mode), and tests can point it at a throwaway database.
    /// </summary>
    public interface IDbConnectionFactory
    {
        /// <summary>Creates a new, unopened connection. The caller owns and disposes it.</summary>
        IDbConnection CreateConnection();
    }

    public sealed class SqliteConnectionFactory : IDbConnectionFactory
    {
        private readonly Func<string> _connectionString;

        /// <param name="connectionString">
        /// Evaluated on every call, so a database location changed in Settings takes effect immediately.
        /// </param>
        public SqliteConnectionFactory(Func<string> connectionString) => _connectionString = connectionString;

        public SqliteConnectionFactory(string connectionString) : this(() => connectionString) { }

        public IDbConnection CreateConnection() => new SqliteConnection(_connectionString());
    }

    public sealed class NpgsqlConnectionFactory : IDbConnectionFactory
    {
        private readonly Func<string> _connectionString;

        public NpgsqlConnectionFactory(Func<string> connectionString) => _connectionString = connectionString;

        public NpgsqlConnectionFactory(string connectionString) : this(() => connectionString) { }

        public IDbConnection CreateConnection() => new NpgsqlConnection(_connectionString());
    }

    /// <summary>The application's two databases, configured from the files in <see cref="AppPaths"/>.</summary>
    public static class DbConnectionFactories
    {
        public static IDbConnectionFactory Local { get; } =
            new SqliteConnectionFactory(DataConnection.GetLocalDataSource);

        public static IDbConnectionFactory Server { get; } =
            new NpgsqlConnectionFactory(DataConnection.GetServerConnectionString);
    }
}
