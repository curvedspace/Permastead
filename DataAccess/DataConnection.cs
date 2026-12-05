using System.Data;

using Dapper;

using Microsoft.Data.Sqlite;


namespace DataAccess
{

    public static class DataConnection
    {
        public const int SearchTextLength = 250;

        public static string GetLocalDataSource()
        {
            return @"data source=" + GetDefaultDatabaseLocation() + ";";
        }

        public static string GetServerDataSource()
        {
            return GetServerConnectionString();
        }

        public static string GetDefaultDatabaseLocation()
        {
            // A db_location.txt file in the config folder can point at a custom database file.
            var dbLocation = ReadConfigText(AppPaths.DatabaseLocationFile);

            return string.IsNullOrEmpty(dbLocation) ? AppPaths.DefaultDatabaseFile : dbLocation;
        }

        public static void SetDefaultDatabaseLocation(string dbLocation)
        {
            AppPaths.EnsureConfigFolder();
            File.WriteAllText(AppPaths.DatabaseLocationFile, dbLocation);
        }

        public static string GetServerConnectionString()
        {
            return ReadConfigText(AppPaths.ServerConnectionStringFile);
        }

        public static long GetCurrentUserId()
        {
            const long defaultUserId = 2; // default to main user

            var text = ReadConfigText(AppPaths.CurrentUserFile);
            return long.TryParse(text, out var userId) ? userId : defaultUserId;
        }

        public static bool SetCurrentUserId(long userId)
        {
            try
            {
                AppPaths.EnsureConfigFolder();
                File.WriteAllText(AppPaths.CurrentUserFile, userId.ToString().Trim());
                return true;
            }
            catch (Exception e)
            {
                Serilog.Log.Error(e, "Unable to save the current user id");
                return false;
            }
        }

        public static List<T> LoadDataLocal<T, U>(string sql, U parameters, string connectionString)
        {
            using (IDbConnection connection = new SqliteConnection(connectionString))
            {
                List<T> rows = connection.Query<T>(sql, parameters).ToList();

                return rows;
            }
        }

        /// <summary>
        /// Reads a small config file, trimming whitespace (editors often add a trailing newline).
        /// Returns an empty string if the file does not exist.
        /// </summary>
        private static string ReadConfigText(string path)
        {
            return File.Exists(path) ? File.ReadAllText(path).Trim() : string.Empty;
        }
    }
}
