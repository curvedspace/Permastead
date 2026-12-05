using System.Data;

using Dapper;
using DataAccess.Infrastructure;
using Models;

namespace DataAccess.Repositories
{
    public class QuoteRepository
    {
        private readonly IDbConnectionFactory _db;

        public QuoteRepository(IDbConnectionFactory db) => _db = db;

        /// <summary>
        /// Gets a random current quote, or an empty Quote if there are none.
        /// </summary>
        public Quote GetRandomQuote()
        {
            var q = new Quote();

            // Portable across SQLite and PostgreSQL; a missing end date counts as current.
            var sql = "SELECT id, description, authorname FROM quote " +
                      "WHERE (enddate IS NULL OR enddate > CURRENT_DATE) ORDER BY RANDOM() LIMIT 1";

            using (IDbConnection connection = _db.CreateConnection())
            {
                connection.Open();

                using (IDbCommand command = connection.CreateCommand())
                {
                    command.CommandText = sql;
                    using var dr = command.ExecuteReader();

                    while (dr.Read())
                    {
                        q.Id = Convert.ToInt32(dr["id"]);
                        q.Description = dr["description"].ToString()!;
                        q.AuthorName = dr["authorname"].ToString()!;
                    }
                }

                return q;
            }
        }

        public bool Insert(Quote quote)
        {
            try
            {
                using (IDbConnection db = _db.CreateConnection())
                {
                    string sqlQuery = "INSERT INTO Quote (Description, AuthorName, CreationDate, StartDate, EndDate) " + 
                        "VALUES(@Description,@AuthorName,CURRENT_DATE,@StartDate,@EndDate);";

                    return (db.Execute(sqlQuery, quote) == 1);
                }
            }
            catch
            {
                return false;
            }
        }
        
        public DataTable GetAll()
        {
            var dt = new DataTable();
            var sql = "SELECT * FROM quote ";

            using (IDbConnection connection = _db.CreateConnection())
            {
                connection.Open();

                using (IDbCommand command = connection.CreateCommand())
                {
                    command.CommandText = sql;  
                    using var dr = command.ExecuteReader();
                    dt.Load(dr);
                }

                return dt;
            }
        }
        
        public bool Delete(Quote quote)
        {
            try
            {
                using (IDbConnection db = _db.CreateConnection())
                {
                    string sqlQuery = "UPDATE Quote SET EndDate = @EndDate WHERE Id = @Id;";

                    return (db.Execute(sqlQuery, quote) == 1);
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
