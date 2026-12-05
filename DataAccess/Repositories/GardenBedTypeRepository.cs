using DataAccess.Infrastructure;
using Dapper;

using Models;

using System.Data;


namespace DataAccess.Repositories
{
    public class GardenBedTypeRepository
    {
        private readonly IDbConnectionFactory _db;

        public GardenBedTypeRepository(IDbConnectionFactory db) => _db = db;

        public List<GardenBedType> GetAll()
        {
            try
            {
                using (IDbConnection db = _db.CreateConnection())
                {
                    string sqlQuery = "SELECT * FROM GardenBedType ORDER BY Description;";

                    return db.Query<GardenBedType>(sqlQuery).ToList();
                }
            }
            catch
            {
                return new List<GardenBedType>();
            }
        }
        
        public bool Insert(GardenBedType gbt)
        {
            try
            {
                using (IDbConnection db = _db.CreateConnection())
                {
                    string sqlQuery = "INSERT INTO GardenBedType (Code, Description, CreationDate, StartDate, EndDate, AuthorId) " +
                        "VALUES(@Code, @Description, CURRENT_DATE, @StartDate, @EndDate, @AuthorId);";
        
                    return (db.Execute(sqlQuery, gbt) == 1);
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
