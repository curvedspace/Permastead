using Dapper;

using Models;

using DataAccess.Infrastructure;
using System.Data;


namespace DataAccess.Repositories;

public class GardenBedRepository
{
    private readonly IDbConnectionFactory _db;

    public GardenBedRepository(IDbConnectionFactory db) => _db = db;

    public List<GardenBed> GetAll()
    {
        try
        {
            using (IDbConnection db = _db.CreateConnection())
            {
                string sqlQuery = "SELECT * FROM GardenBed ORDER BY Description;";

                return db.Query<GardenBed>(sqlQuery).ToList();
            }
        }
        catch
        {
            return new List<GardenBed>();
        }
    }
    
    public GardenBed GetFromId(long id)
    {
        GardenBed bed = new GardenBed();
        
        try
        {
            string sql = "SELECT Id, Code, Description, PermacultureZone, GardenBedTypeId, " + 
                         "CreationDate, StartDate, EndDate, AuthorId FROM GardenBed WHERE Id = @Id;";
            
            
            using (IDbConnection connection = _db.CreateConnection())
            {
                connection.Open();

                using (IDbCommand command = connection.CreateCommand())
                {
                    command.CommandText = sql;
                    command.AddParameter("@Id", id);
                
                    var dr = command.ExecuteReader();

                    while (dr.Read())
                    {
                        bed = new GardenBed();
                        
                        bed.Id = Convert.ToInt64(dr[0].ToString());
                        bed.Code = dr[1].ToString()!;
                        bed.Description = dr[2].ToString()!;
                        bed.PermacultureZone = Convert.ToInt64(dr[3].ToString());
                        bed.Type.Id = Convert.ToInt64(dr[4].ToString());

                        bed.CreationDate = Convert.ToDateTime(dr[5].ToString());
                        bed.StartDate = Convert.ToDateTime(dr[6].ToString());
                        bed.EndDate = Convert.ToDateTime(dr[7].ToString());

                        bed.Author = new Person();
                        bed.Author.Id = Convert.ToInt64(dr[8].ToString());
                        
                    }
                }
            }

            return bed;
        }
        catch
        {
            return new GardenBed();
        }
    }
    
    public bool Insert(GardenBed gb)
    {
        try
        {
            using (IDbConnection db = _db.CreateConnection())
            {
                string sqlQuery = "INSERT INTO GardenBed (Code, Description, LocationId, PermacultureZone, GardenBedTypeId, AuthorId, CreationDate, StartDate, EndDate) " +
                                  "VALUES(@Code, @Description, @LocationId, @PermacultureZone, @GardenBedTypeId, @AuthorId, CURRENT_DATE, @StartDate, @EndDate);";
        
                return (db.Execute(sqlQuery, gb) == 1);
            }
        }
        catch
        {
            return false;
        }
    }
    
    public bool Update(GardenBed gb)
    {
        try
        {
            using (IDbConnection db = _db.CreateConnection())
            {
                string sqlQuery = "UPDATE GardenBed SET Code = @Code, Description = @Description, StartDate = @StartDate, EndDate = @EndDate, " +
                                  "PermacultureZone = @PermacultureZone, LocationId = @LocationId, GardenBedTypeId = @GardenBedTypeId, AuthorId = @AuthorId " + 
                                  "WHERE Id = @Id;";

                return (db.Execute(sqlQuery, gb) == 1);
            }
        }
        catch
        {
            return false;
        }
    }
}