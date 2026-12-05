using System.Data;

namespace DataAccess
{
    public static class DbCommandExtensions
    {
        /// <summary>
        /// Adds a named parameter to an ADO.NET command in a provider-agnostic way
        /// (works for both SqliteCommand and NpgsqlCommand).
        /// </summary>
        public static IDbCommand AddParameter(this IDbCommand command, string name, object? value)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value ?? DBNull.Value;
            command.Parameters.Add(parameter);
            return command;
        }

        /// <summary>
        /// Builds a "contains" LIKE pattern for a search term. The term is bound as a
        /// parameter, so quotes and other SQL characters in user input are safe.
        /// </summary>
        public static string ContainsPattern(string? searchText, bool lowerCase = true)
        {
            var text = searchText ?? string.Empty;
            return "%" + (lowerCase ? text.ToLowerInvariant() : text) + "%";
        }
    }
}
