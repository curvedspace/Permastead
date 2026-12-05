using DataAccess.Infrastructure;
using System.Data;
using Dapper;
using Models;

namespace DataAccess.Repositories;

public class AnEventTypeRepository
{
    private readonly IDbConnectionFactory _db;

    public AnEventTypeRepository(IDbConnectionFactory db) => _db = db;

    public List<AnEventType> GetAll()
    {
        try
        {
            using (IDbConnection db = _db.CreateConnection())
            {
                string sqlQuery = "SELECT * FROM EventType ORDER BY Description;";

                return db.Query<AnEventType>(sqlQuery).ToList();
            }
        }
        catch
        {
            return new List<AnEventType>();
        }
    }
    
    public AnEventType? GetFromCode(string code)
    {
        try
        {
            using (IDbConnection db = _db.CreateConnection())
            {
                string sqlQuery = "SELECT * FROM EventType WHERE Code = @Code;";

                return db.QueryFirstOrDefault<AnEventType>(sqlQuery, new { Code = code });
            }
        }
        catch
        {
            return null;
        }            
    }
    
    public AnEventType? GetFromId(long id)
    {
        try
        {
            using (IDbConnection db = _db.CreateConnection())
            {
                string sqlQuery = "SELECT * FROM EventType WHERE Id = @Id;";

                return db.QueryFirstOrDefault<AnEventType>(sqlQuery, new { Id = id });
            }
        }
        catch
        {
            return null;
        }
    }

    public bool Insert(AnEventType anEventType)
    {
        try
        {
            using (IDbConnection db = _db.CreateConnection())
            {
                string sqlQuery = "INSERT INTO EventType (Description, CreationDate, StartDate, EndDate) " +
                                  "VALUES(@Description, CURRENT_DATE, @StartDate, @EndDate);";

                return (db.Execute(sqlQuery, anEventType) == 1);
            }
        }
        catch
        {
            return false;
        }
    }
}
