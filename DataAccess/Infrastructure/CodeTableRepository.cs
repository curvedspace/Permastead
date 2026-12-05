using Dapper;

using Models;

namespace DataAccess.Infrastructure
{
    /// <summary>
    /// Describes how a code table (a lookup table of types, statuses, etc.) is stored.
    /// Column names are fixed identifiers from code, never user input.
    /// </summary>
    /// <param name="Table">Table name.</param>
    /// <param name="InsertColumns">Columns written on insert, in addition to CreationDate (set to CURRENT_DATE).</param>
    /// <param name="UpdateColumns">Columns written on update, or null if the table is never updated.</param>
    public sealed record CodeTableDefinition(string Table, string[] InsertColumns, string[]? UpdateColumns = null);

    /// <summary>
    /// Data access for a lookup table (types, statuses, ...) on either database.
    /// T is usually a <see cref="CodeTable"/>, but any class whose properties match the
    /// table's columns works (some lookup models don't derive from CodeTable).
    /// Failures are logged and reported as an empty list / null / false, matching the
    /// behaviour of the per-table repositories this replaces.
    /// </summary>
    public class CodeTableRepository<T> where T : class
    {
        private readonly IDbConnectionFactory _connections;
        private readonly CodeTableDefinition _definition;

        private readonly string _selectAllSql;
        private readonly string _selectByIdSql;
        private readonly string _selectByCodeSql;
        private readonly string _insertSql;
        private readonly string? _updateSql;

        public CodeTableRepository(IDbConnectionFactory connections, CodeTableDefinition definition)
        {
            _connections = connections;
            _definition = definition;

            var table = definition.Table;
            _selectAllSql = $"SELECT * FROM {table} ORDER BY Description;";
            _selectByIdSql = $"SELECT * FROM {table} WHERE Id = @Id;";
            _selectByCodeSql = $"SELECT * FROM {table} WHERE Code = @Code;";

            var insertColumns = string.Join(", ", definition.InsertColumns);
            var insertValues = string.Join(", ", definition.InsertColumns.Select(c => "@" + c));
            _insertSql = $"INSERT INTO {table} ({insertColumns}, CreationDate) VALUES({insertValues}, CURRENT_DATE);";

            if (definition.UpdateColumns is { Length: > 0 } updateColumns)
            {
                var assignments = string.Join(", ", updateColumns.Select(c => $"{c} = @{c}"));
                _updateSql = $"UPDATE {table} SET {assignments} WHERE Id = @Id;";
            }
        }

        public List<T> GetAll() =>
            Run(db => db.Query<T>(_selectAllSql).ToList(), new List<T>(), nameof(GetAll));

        public T? GetById(long id) =>
            Run(db => db.QueryFirstOrDefault<T>(_selectByIdSql, new { Id = id }), null, nameof(GetById));

        public T? GetByCode(string code) =>
            Run(db => db.QueryFirstOrDefault<T>(_selectByCodeSql, new { Code = code }), null, nameof(GetByCode));

        public bool Insert(T item) =>
            Run(db => db.Execute(_insertSql, item) == 1, false, nameof(Insert));

        public bool Update(T item) =>
            Run(db => db.Execute(RequireUpdateSql(), item) == 1, false, nameof(Update));

        public Task<List<T>> GetAllAsync() =>
            RunAsync(async db => (await db.QueryAsync<T>(_selectAllSql)).ToList(), new List<T>(), nameof(GetAllAsync));

        public Task<bool> InsertAsync(T item) =>
            RunAsync(async db => await db.ExecuteAsync(_insertSql, item) == 1, false, nameof(InsertAsync));

        public Task<bool> UpdateAsync(T item) =>
            RunAsync(async db => await db.ExecuteAsync(RequireUpdateSql(), item) == 1, false, nameof(UpdateAsync));

        private string RequireUpdateSql() =>
            _updateSql ?? throw new NotSupportedException($"{_definition.Table} does not support updates.");

        private TResult Run<TResult>(Func<System.Data.IDbConnection, TResult> action, TResult fallback, string operation)
        {
            try
            {
                using var db = _connections.CreateConnection();
                return action(db);
            }
            catch (Exception e)
            {
                Serilog.Log.Error(e, "{Operation} failed on table {Table}", operation, _definition.Table);
                return fallback;
            }
        }

        private async Task<TResult> RunAsync<TResult>(Func<System.Data.IDbConnection, Task<TResult>> action, TResult fallback, string operation)
        {
            try
            {
                using var db = _connections.CreateConnection();
                return await action(db);
            }
            catch (Exception e)
            {
                Serilog.Log.Error(e, "{Operation} failed on table {Table}", operation, _definition.Table);
                return fallback;
            }
        }
    }
}
