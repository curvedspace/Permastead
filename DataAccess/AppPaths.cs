namespace DataAccess
{
    /// <summary>
    /// Locations of Permastead's per-user files. Everything lives under
    /// ~/.config/permastead (%USERPROFILE%\.config\permastead on Windows), which is
    /// where existing installs already keep their data, so these paths must not change.
    /// </summary>
    public static class AppPaths
    {
        public static string ConfigFolder { get; } = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config", "permastead");

        /// <summary>Default SQLite database location, used when db_location.txt is absent.</summary>
        public static string DefaultDatabaseFile => GetConfigFile("permastead.db");

        /// <summary>Optional file containing a custom SQLite database path.</summary>
        public static string DatabaseLocationFile => GetConfigFile("db_location.txt");

        /// <summary>File containing the PostgreSQL connection string for server mode.</summary>
        public static string ServerConnectionStringFile => GetConfigFile("pg_connection_string.txt");

        public static string CurrentUserFile => GetConfigFile("current_user.txt");

        public static string LogFile => GetConfigFile("log.txt");

        public static string PlantImagesFolder => Path.Combine(ConfigFolder, "images", "plants");

        public static string PropertyImagesFolder => Path.Combine(ConfigFolder, "images", "properties");

        public static string GetPlantImageFile(long plantId) => Path.Combine(PlantImagesFolder, plantId + ".png");

        public static string GetPropertyImageFile(string homesteadName) => Path.Combine(PropertyImagesFolder, homesteadName + ".png");

        public static string GetConfigFile(string fileName) => Path.Combine(ConfigFolder, fileName);

        /// <summary>Creates the config folder if it does not exist yet.</summary>
        public static void EnsureConfigFolder() => Directory.CreateDirectory(ConfigFolder);
    }
}
