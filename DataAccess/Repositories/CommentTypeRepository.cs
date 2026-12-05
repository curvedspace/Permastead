using DataAccess.Infrastructure;
using Models;
using System.Data;

using Dapper;

namespace DataAccess.Repositories
{
    public class CommentTypeRepository
    {
        private readonly IDbConnectionFactory _db;

        public CommentTypeRepository(IDbConnectionFactory db) => _db = db;

        public List<CommentType> GetAll()
        {
            try
            {
                using (IDbConnection db = _db.CreateConnection())
                {
                    string sqlQuery = "SELECT * FROM CommentType;";

                    return db.Query<CommentType>(sqlQuery).ToList();
                }
            }
            catch
            {
                return new List<CommentType>();
            }
        }
        
        public bool Insert(CommentType commentType)
        {
            try
            {
                using (IDbConnection db = _db.CreateConnection())
                {
                    string sqlQuery = "INSERT INTO CommentType (Code, Description, CreationDate, StartDate, EndDate, AuthorId) " +
                        "VALUES(@Code, @Description, CURRENT_DATE, @StartDate, @EndDate, @AuthorId);";

                    return (db.Execute(sqlQuery, commentType) == 1);
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
