using DataAccess.Infrastructure;

namespace Services
{
    /// <summary>
    /// Indicates if the service is off-grid (local) or on-grid (server).
    /// Local services utilize the sqlite database while server is postegres.
    /// </summary>
    public enum ServiceMode
    {
        Local = 0,
        Server
    }

    public static class ServiceModeExtensions
    {
        /// <summary>The connection factory for the database this mode uses.</summary>
        public static IDbConnectionFactory Connections(this ServiceMode mode) =>
            mode == ServiceMode.Local ? DbConnectionFactories.Local : DbConnectionFactories.Server;
    }
}
