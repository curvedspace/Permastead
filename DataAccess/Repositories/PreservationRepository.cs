using System.Data;
using DataAccess.Infrastructure;
using Models;

namespace DataAccess.Repositories;

public class PreservationRepository
{
    private readonly IDbConnectionFactory _db;

    public PreservationRepository(IDbConnectionFactory db) => _db = db;

    public List<FoodPreservation> GetAll()
    {
        try
        {
            var foodPreservations = new List<FoodPreservation>();
            FoodPreservation item;

            string sqlQuery = "select p.id, p.description, p.creationdate, p.startdate, p.enddate, p.rating, p.measurement, " +
            "p.measurementtypeid, m.code, m.description, p.comment, p.preservationtypeid,  " +
            "pt.description, p.authorid, p2.firstname, p2.lastname, p.harvestid, h.description, p.preservationstatusid, ps.description " +
            "from preservation p, preservationtype pt, measurementtype m, person p2, harvest h, preservationstatus ps  " +
            "where p.measurementtypeid = m.id  " +
            "and p.preservationtypeid = pt.id  " +
            "and p.preservationstatusid = ps.id  " +
            "and p.authorid = p2.id  " +
            "and p.harvestid = h.id  " +
            "union  " +
            "select p.id, p.description, p.creationdate, p.startdate, p.enddate, p.rating, p.measurement,  " +
            "p.measurementtypeid, m.code, m.description, p.comment, p.preservationtypeid,  " +
            "pt.description, p.authorid, p2.firstname, p2.lastname, p.harvestid, 'Unavailable', p.preservationstatusid, ps.description  " +
            "from preservation p, preservationtype pt, measurementtype m, person p2, preservationstatus ps  " +
            "where p.measurementtypeid = m.id  " +
            "and p.preservationtypeid = pt.id  " +
            "and p.preservationstatusid = ps.id  " +
            "and p.authorid = p2.id  " +
            "and (p.harvestid is null or p.harvestid = 0)";

            using (IDbConnection connection = _db.CreateConnection())
            {
                connection.Open();

                using (IDbCommand command = connection.CreateCommand())
                {
                    command.CommandText = sqlQuery;
                    var dr = command.ExecuteReader();

                    while (dr.Read())
                    {
                        item = new FoodPreservation();
                        item.Id = Convert.ToInt64(dr[0].ToString());
                        item.Name = dr[1].ToString()!;
                        item.CreationDate = Convert.ToDateTime(dr[2].ToString());
                        item.StartDate = Convert.ToDateTime(dr[3].ToString());
                        
                        if (dr[4] != DBNull.Value)
                        {
                            item.EndDate = Convert.ToDateTime(dr[4].ToString());
                        }
                        
                        item.Rating = Convert.ToInt64(dr[5].ToString());
                        item.Measurement = Convert.ToInt64(dr[6].ToString());
                        item.Units.Id = Convert.ToInt64(dr[7].ToString());
                        item.Units.Code = dr[8].ToString()!;
                        item.Units.Description = dr[9].ToString()!;
                        item.Comment = dr[10].ToString()!;
                            
                        if (item.PreservationType != null)
                        {
                            item.PreservationType.Id = Convert.ToInt64(dr[11].ToString());
                            item.PreservationType.Description = dr[12].ToString()!;
                        }
                        
                        item.Author = new Person();
                        item.Author.Id = Convert.ToInt64(dr[13].ToString());
                        item.Author.FirstName = dr[14].ToString();
                        item.Author.LastName = dr[15].ToString();

                        if (dr[16] != DBNull.Value)
                        {
                            item.Harvest.Id = Convert.ToInt64(dr[16].ToString());
                        }
                        else
                        {
                            item.Harvest.Id = 0;
                        }
                        
                        item.Harvest.Description = dr[17].ToString();
                        
                        // a preservation may not have a status yet
                        item.PreservationStatus.Id = dr[18] != DBNull.Value ? Convert.ToInt64(dr[18]) : 0;
                        item.PreservationStatus.Description = dr[19].ToString() ?? "";
                        
                        foodPreservations.Add(item);
                    }
                }
            }

            foodPreservations = foodPreservations.OrderByDescending(h => h.StartDate).ToList();
            return foodPreservations;
        }
        catch
        {
            return new List<FoodPreservation>();
        }
    }
    
    public bool Insert(FoodPreservation item)
    {
        try
        {
            bool rtnValue = false;
            
            using (var connection = _db.CreateConnection())
            {
                string sqlQuery = "INSERT INTO Preservation (PreservationTypeId, PreservationStatusId, HarvestId, Description, Measurement, Rating, MeasurementTypeId, Comment, AuthorId, CreationDate, StartDate, EndDate) " +
                                  "VALUES(:preservationTypeId, :preservationStatusId, :harvestId, :description, :measurement, :rating, :measurementTypeId, :comment, :authorId, CURRENT_DATE, :startDate, :endDate);";
        
                connection.Open();

                using (IDbCommand command = connection.CreateCommand())
                {
                    command.CommandText = sqlQuery;
                    
                    command.AddParameter(":description", item.Name);
                    command.AddParameter(":startDate", item.StartDate);
                    command.AddParameter(":endDate", item.EndDate);
                    command.AddParameter(":measurement", item.Measurement);
                    command.AddParameter(":rating", item.Rating);
                    command.AddParameter(":measurementTypeId", item.MeasurementTypeId);
                    command.AddParameter(":comment", item.Comment);
                    command.AddParameter(":authorId", item.Author!.Id);
                    command.AddParameter(":harvestId", item.HarvestId);
                    command.AddParameter(":preservationStatusId", item.PreservationStatusId);
                    command.AddParameter(":preservationTypeId", item.PreservationTypeId);
                    
                    rtnValue = (command.ExecuteNonQuery() == 1);
                }

            }
            
            return rtnValue;
        }
        catch
        {
            return false;
        }
    }
    
    public bool Update(FoodPreservation item)
    {
        try
        {
            bool rtnValue = false;
            
            using (var connection = _db.CreateConnection())
            {
                string sqlQuery = "UPDATE Preservation SET Description = :description, StartDate = :startDate, EndDate = :endDate, Measurement = :measurement, Rating = :rating, " +
                                  "MeasurementTypeId = :measurementTypeId, Comment = :comment, AuthorId = :authorId, HarvestId = :harvestId, PreservationTypeId = :preservationTypeId, " + 
                                  "PreservationStatusId = :preservationStatusId " + 
                                  "WHERE Id = :id;";

                connection.Open();

                using (IDbCommand command = connection.CreateCommand())
                {
                    command.CommandText = sqlQuery;
                    
                    command.AddParameter(":description", item.Name);
                    command.AddParameter(":startDate", item.StartDate);
                    command.AddParameter(":endDate", item.EndDate);
                    command.AddParameter(":measurement", item.Measurement);
                    command.AddParameter(":rating", item.Rating);
                    command.AddParameter(":measurementTypeId", item.MeasurementTypeId);
                    command.AddParameter(":comment", item.Comment);
                    command.AddParameter(":authorId", item.Author!.Id);
                    command.AddParameter(":harvestId", item.HarvestId);
                    command.AddParameter(":preservationTypeId", item.PreservationTypeId);
                    command.AddParameter(":preservationStatusId", item.PreservationStatusId);
                    command.AddParameter(":id", item.Id);
                    
                    rtnValue = (command.ExecuteNonQuery() == 1);
                }
                
            }
            
            return rtnValue;
        }
        catch
        {
            return false;
        }
    }
    
    public bool InsertPreservationObservation(FoodPreservationObservation obs)
    {
        var rtnValue = false;

        var sql = "INSERT INTO PreservationObservation (PreservationId, Comment, CreationDate, StartDate, EndDate, CommentTypeId, AuthorId) " +
                  "VALUES(:preservationId, :comment, CURRENT_DATE, CURRENT_DATE, '9999-12-31', :commentTypeId, :authorId) ";

        using (var connection = _db.CreateConnection())
        {
            connection.Open();

            using (IDbCommand command = connection.CreateCommand())
            {
                command.CommandText = sql;
                command.AddParameter(":preservationId", obs.FoodPreservationId);
                command.AddParameter(":comment", obs.Comment);
                command.AddParameter(":commentTypeId", obs.CommentType!.Id);
                command.AddParameter(":authorId", obs.Author!.Id);

                rtnValue = (command.ExecuteNonQuery() == 1);
            }
        }

        return rtnValue;
    }
    
    public bool UpdatePreservationObservation(Observation obs)
    {
        var rtnValue = false;

        var sql = "UPDATE PreservationObservation SET Comment = @Comment  " +
                  "WHERE  id = @Id; ";

        using (var connection = _db.CreateConnection())
        {
            connection.Open();

            using (IDbCommand command = connection.CreateCommand())
            {
                command.CommandText = sql;
                command.AddParameter(":id", obs.Id);
                command.AddParameter(":comment", obs.Comment);

                rtnValue = (command.ExecuteNonQuery() == 1);
            }
        }

        return rtnValue;
    }

    public List<FoodPreservationObservation> GetAllPreservationObservations()
    {
        {
            var myObs = new List<FoodPreservationObservation>();
            FoodPreservationObservation o;

            var sql = "SELECT o.Comment, o.CreationDate, o.StartDate, o.EndDate, o.CommentTypeId, " +
                      "ct.Description, o.AuthorId, p.FirstName, p.LastName, o.Id, o.PreservationId, a.Description " +
                      "FROM PreservationObservation o, CommentType ct, Person p, Preservation a " +
                      "WHERE ct.Id = o.CommentTypeId " +
                      "AND o.PreservationId = a.Id " +
                      "AND p.Id = o.AuthorId ORDER BY o.Id DESC";

            using (IDbConnection connection = _db.CreateConnection())
            {
                connection.Open();

                using (IDbCommand command = connection.CreateCommand())
                {
                    command.CommandText = sql;
                    
                    var dr = command.ExecuteReader();

                    while (dr.Read())
                    {
                        o = new FoodPreservationObservation();
                        
                        o.Comment = dr[0].ToString()!;
                        o.CreationDate = Convert.ToDateTime(dr[1].ToString());
                        o.StartDate = Convert.ToDateTime(dr[2].ToString());
                        o.EndDate = Convert.ToDateTime(dr[3].ToString());

                        o.CommentType = new CommentType();
                        o.CommentType.Id = Convert.ToInt64(dr[4].ToString());
                        o.CommentType.Description = dr[5].ToString();

                        o.Author = new Person();
                        o.Author.Id = Convert.ToInt64(dr[6].ToString());
                        o.Author.FirstName = dr[7].ToString();
                        o.Author.LastName = dr[8].ToString();

                        o.Id = Convert.ToInt64(dr[9].ToString());
                        o.FoodPreservation.Id = Convert.ToInt64(dr[10].ToString());
                        o.FoodPreservation.Name = dr[11].ToString()!;
                        
                        o.AsOfDate = o.CreationDate;

                        myObs.Add(o);
                    }
                }

                return myObs;
            }
        }
    }
      
    public List<FoodPreservationObservation> GetAllObservationsForPreservation(long preservationId)
    {
        {
            var myObs = new List<FoodPreservationObservation>();
            FoodPreservationObservation o;

            var sql = "SELECT o.Comment, o.CreationDate, o.StartDate, o.EndDate, o.CommentTypeId, " +
                      "ct.Description, o.AuthorId, p.FirstName, p.LastName, o.Id, o.PreservationId, a.Description " +
                      "FROM PreservationObservation o, CommentType ct, Person p, Preservation a " +
                      "WHERE ct.Id = o.CommentTypeId " +
                      "AND o.PreservationId = a.Id " +
                      "AND o.PreservationId = @Id " +
                      "AND p.Id = o.AuthorId ORDER BY o.Id DESC";

            using (IDbConnection connection = _db.CreateConnection())
            {
                connection.Open();

                using (IDbCommand command = connection.CreateCommand())
                {
                    command.CommandText = sql;
                    command.AddParameter("@Id", preservationId);
                    
                    var dr = command.ExecuteReader();

                    while (dr.Read())
                    {
                        o = new FoodPreservationObservation();
                        
                        o.Comment = dr[0].ToString()!;
                        o.CreationDate = Convert.ToDateTime(dr[1].ToString());
                        o.StartDate = Convert.ToDateTime(dr[2].ToString());
                        o.EndDate = Convert.ToDateTime(dr[3].ToString());

                        o.CommentType = new CommentType();
                        o.CommentType.Id = Convert.ToInt64(dr[4].ToString());
                        o.CommentType.Description = dr[5].ToString();

                        o.Author = new Person();
                        o.Author.Id = Convert.ToInt64(dr[6].ToString());
                        o.Author.FirstName = dr[7].ToString();
                        o.Author.LastName = dr[8].ToString();

                        o.Id = Convert.ToInt64(dr[9].ToString());
                        o.FoodPreservation.Id = Convert.ToInt64(dr[10].ToString());
                        o.FoodPreservation.Name = dr[11].ToString()!;
                        
                        o.AsOfDate = o.CreationDate;

                        myObs.Add(o);
                    }
                }

                return myObs;
            }
        }
    }
    
    public Observation GetObservationById(long id)
    {
        Observation o = null;

        var sql = "SELECT o.Comment, o.CreationDate, o.StartDate, o.EndDate, o.CommentTypeId, " +
                  "ct.Description, o.AuthorId, p.FirstName, p.LastName, o.Id " +
                  "FROM PreservationObservation o, CommentType ct, Person p " +
                  "WHERE ct.Id = o.CommentTypeId " +
                  "AND o.Id = @id " +
                  "AND p.Id = o.AuthorId ";

        using (IDbConnection connection = _db.CreateConnection())
        {
            connection.Open();

            using (IDbCommand command = connection.CreateCommand())
            {
                command.CommandText = sql;
                command.AddParameter("@id", id);
                var dr = command.ExecuteReader();

                while (dr.Read())
                {
                    o = new Observation();

                    o.Comment = dr[0].ToString()!;
                    o.CreationDate = Convert.ToDateTime(dr[1].ToString());
                    o.StartDate = Convert.ToDateTime(dr[2].ToString());
                    o.EndDate = Convert.ToDateTime(dr[3].ToString());

                    o.CommentType = new CommentType();
                    o.CommentType.Id = Convert.ToInt64(dr[4].ToString());
                    o.CommentType.Description = dr[5].ToString();

                    o.Author = new Person();
                    o.Author.Id = Convert.ToInt64(dr[6].ToString());
                    o.Author.FirstName = dr[7].ToString();
                    o.Author.LastName = dr[8].ToString();

                    o.Id = Convert.ToInt64(dr[9].ToString());
                    o.AsOfDate = o.CreationDate;

                }
            }
        }

        return o;
    }
}