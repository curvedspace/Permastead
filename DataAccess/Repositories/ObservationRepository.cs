
using System;
using System.Data;
using System.Collections.Generic;

using Dapper;
using Models;
using System.Text;
using Common;
using DataAccess.Infrastructure;

namespace DataAccess.Repositories
{
    public class ObservationRepository
    {
        private readonly IDbConnectionFactory _db;

        public ObservationRepository(IDbConnectionFactory db) => _db = db;

        public List<Observation> GetObservations()
        {
            var myObs = new List<Observation>();
            Observation o;

            var sql = "SELECT o.Comment, o.CreationDate, o.StartDate, o.EndDate, o.CommentTypeId, " +
                "ct.Description, o.AuthorId, p.FirstName, p.LastName, o.Id " +
                "FROM Observation o, CommentType ct, Person p " +
                "WHERE ct.Id = o.CommentTypeId " +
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

                        myObs.Add(o);
                    }
                }

                return myObs;
            }
        }
        
        public Observation GetObservationById(long id)
        {
            Observation o = null;

            var sql = "SELECT o.Comment, o.CreationDate, o.StartDate, o.EndDate, o.CommentTypeId, " +
                      "ct.Description, o.AuthorId, p.FirstName, p.LastName, o.Id " +
                      "FROM Observation o, CommentType ct, Person p " +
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

        public Observation GetYearInReviewObservation(int year)
        {
            Observation o = null;

            var sql = "SELECT o.Comment, o.CreationDate, o.StartDate, o.EndDate, o.CommentTypeId, " +
                      "ct.Description, o.AuthorId, p.FirstName, p.LastName, o.Id " +
                      "FROM Observation o, CommentType ct, Person p " +
                      "WHERE ct.Id = o.CommentTypeId AND ct.code = 'YIR' " +
                      "AND o.StartDate > @yearStart AND o.StartDate < @nextYearStart " +
                      "AND p.Id = o.AuthorId ORDER BY o.Id DESC";

            using (IDbConnection connection = _db.CreateConnection())
            {
                connection.Open();

                using (IDbCommand command = connection.CreateCommand())
                {
                    command.CommandText = sql;
                    // Year in review records start on 1 January. The bounds sit a second before each
                    // 1 January so a match works whether SQLite stored the date with or without a time.
                    command.AddParameter("@yearStart", new DateTime(year, 1, 1).AddSeconds(-1));
                    command.AddParameter("@nextYearStart", new DateTime(year + 1, 1, 1).AddSeconds(-1));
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
        
        /// <summary>
        /// The creation date of the oldest observation, or today if there are none.
        /// </summary>
        public DateTime GetEarliestObservationDate()
        {
            using (IDbConnection connection = _db.CreateConnection())
            {
                // SQLite returns text and PostgreSQL a timestamp; both convert. NULL means no observations.
                var first = connection.ExecuteScalar<object>("SELECT MIN(o.CreationDate) FROM Observation o");

                return first == null || first == DBNull.Value ? DateTime.Today : Convert.ToDateTime(first);
            }
        }
        
        public StringBuilder SearchObservations(string searchTerm)
        {
            var sql = "SELECT o.Comment, o.CreationDate FROM Observation o WHERE o.Comment LIKE @pattern ORDER BY o.CreationDate DESC";
            var sb = new StringBuilder();

            using (IDbConnection connection = _db.CreateConnection())
            {
                connection.Open();

                using (IDbCommand command = connection.CreateCommand())
                {
                    command.CommandText = sql;
                    command.AddParameter("@pattern", DbCommandExtensions.ContainsPattern(searchTerm, lowerCase: false));
                    var dr = command.ExecuteReader();

                    while (dr.Read())
                    {
                        sb.AppendLine("(" + Convert.ToDateTime(dr[1].ToString()).ToString("yyyy-MMM-dd") + "): " + dr[0].ToString());

                    }
                }
            }

            return sb;
        }

        public List<SearchResult> GetSearchResults(string searchText)
        {
            var sql = "SELECT o.Comment, o.CreationDate, o.Id, ct.Description " + 
                "FROM Observation o, CommentType ct WHERE ct.Id = o.CommentTypeId AND lower(o.Comment) LIKE @pattern ORDER BY o.CreationDate DESC";
            var results = new List<SearchResult>();
            var pattern = DbCommandExtensions.ContainsPattern(searchText);

            using (IDbConnection connection = _db.CreateConnection())
            {
                connection.Open();

                using (IDbCommand command = connection.CreateCommand())
                {
                    command.CommandText = sql;
                    command.AddParameter("@pattern", pattern);
                    var dr = command.ExecuteReader();

                    while (dr.Read())
                    {
                        var result = new SearchResult();
                        result.AsOfDate = Convert.ToDateTime(dr[1].ToString());
                        result.IsCurrent = true;
                        result.Entity.Id =  Convert.ToInt64(dr[2].ToString());
                        result.Entity.Name = "Observation";
                        result.SubType = dr[3].ToString()!;
                        result.FieldName = "Comment";
                        result.SearchText = TextUtils.GetSubstring(dr[0].ToString()!,0,DataConnection.SearchTextLength, true);

                        
                        results.Add(result);
                    }
                }
            }

            
            sql = "SELECT o.Comment, o.CreationDate, o.Id, ct.Description " + 
                  "FROM PersonObservation o, CommentType ct WHERE ct.Id = o.CommentTypeId AND lower(o.Comment) LIKE @pattern ORDER BY o.CreationDate DESC";

            using (IDbConnection connection = _db.CreateConnection())
            {
                connection.Open();

                using (IDbCommand command = connection.CreateCommand())
                {
                    command.CommandText = sql;
                    command.AddParameter("@pattern", pattern);
                    var dr = command.ExecuteReader();

                    while (dr.Read())
                    {
                        var result = new SearchResult();
                        result.AsOfDate = Convert.ToDateTime(dr[1].ToString());
                        result.IsCurrent = true;
                        result.Entity.Id =  Convert.ToInt64(dr[2].ToString());
                        result.Entity.Name = "Observation";
                        result.SubType = dr[3].ToString()!;
                        result.FieldName = "Comment";
                        result.SearchText = TextUtils.GetSubstring(dr[0].ToString()!,0,DataConnection.SearchTextLength, true);
                        
                        results.Add(result);
                    }
                }
            }
            
            // inventory
            sql = "SELECT o.Comment, o.CreationDate, o.Id, ct.Description " + 
                  "FROM InventoryObservation o, CommentType ct WHERE ct.Id = o.CommentTypeId AND lower(o.Comment) LIKE @pattern ORDER BY o.CreationDate DESC";

            using (IDbConnection connection = _db.CreateConnection())
            {
                connection.Open();

                using (IDbCommand command = connection.CreateCommand())
                {
                    command.CommandText = sql;
                    command.AddParameter("@pattern", pattern);
                    var dr = command.ExecuteReader();

                    while (dr.Read())
                    {
                        var result = new SearchResult();
                        result.AsOfDate = Convert.ToDateTime(dr[1].ToString());
                        result.IsCurrent = true;
                        result.Entity.Id = Convert.ToInt64(dr[2].ToString());
                        result.Entity.Name = "Observation";
                        result.SubType = dr[3].ToString()!;
                        result.FieldName = "Comment";
                        result.SearchText =
                            TextUtils.GetSubstring(dr[0].ToString()!, 0, DataConnection.SearchTextLength, true);

                        results.Add(result);
                    }
                }
            }
            
            // animals
            sql = "SELECT o.Comment, o.CreationDate, o.Id, ct.Description " + 
                  "FROM AnimalObservation o, CommentType ct WHERE ct.Id = o.CommentTypeId AND lower(o.Comment) LIKE @pattern ORDER BY o.CreationDate DESC";

            using (IDbConnection connection = _db.CreateConnection())
            {
                connection.Open();

                using (IDbCommand command = connection.CreateCommand())
                {
                    command.CommandText = sql;
                    command.AddParameter("@pattern", pattern);
                    var dr = command.ExecuteReader();

                    while (dr.Read())
                    {
                        var result = new SearchResult();
                        result.AsOfDate = Convert.ToDateTime(dr[1].ToString());
                        result.IsCurrent = true;
                        result.Entity.Id = Convert.ToInt64(dr[2].ToString());
                        result.Entity.Name = "Observation";
                        result.SubType = dr[3].ToString()!;
                        result.FieldName = "Comment";
                        result.SearchText =
                            TextUtils.GetSubstring(dr[0].ToString()!, 0, DataConnection.SearchTextLength, true);

                        results.Add(result);
                    }
                }
            }
            
            // seed packet
            sql = "SELECT o.Comment, o.CreationDate, o.Id, ct.Description " + 
                  "FROM SeedPacketObservation o, CommentType ct WHERE ct.Id = o.CommentTypeId AND lower(o.Comment) LIKE @pattern ORDER BY o.CreationDate DESC";

            using (IDbConnection connection = _db.CreateConnection())
            {
                connection.Open();

                using (IDbCommand command = connection.CreateCommand())
                {
                    command.CommandText = sql;
                    command.AddParameter("@pattern", pattern);
                    var dr = command.ExecuteReader();

                    while (dr.Read())
                    {
                        var result = new SearchResult();
                        result.AsOfDate = Convert.ToDateTime(dr[1].ToString());
                        result.IsCurrent = true;
                        result.Entity.Id = Convert.ToInt64(dr[2].ToString());
                        result.Entity.Name = "Observation";
                        result.SubType = dr[3].ToString()!;
                        result.FieldName = "Comment";
                        result.SearchText =
                            TextUtils.GetSubstring(dr[0].ToString()!, 0, DataConnection.SearchTextLength, true);

                        results.Add(result);
                    }
                }
            }
            
            // planting
            sql = "SELECT o.Comment, o.CreationDate, o.Id, ct.Description " + 
                  "FROM PlantingObservation o, CommentType ct WHERE ct.Id = o.CommentTypeId AND lower(o.Comment) LIKE @pattern ORDER BY o.CreationDate DESC";

            using (IDbConnection connection = _db.CreateConnection())
            {
                connection.Open();

                using (IDbCommand command = connection.CreateCommand())
                {
                    command.CommandText = sql;
                    command.AddParameter("@pattern", pattern);
                    var dr = command.ExecuteReader();

                    while (dr.Read())
                    {
                        var result = new SearchResult();
                        result.AsOfDate = Convert.ToDateTime(dr[1].ToString());
                        result.IsCurrent = true;
                        result.Entity.Id = Convert.ToInt64(dr[2].ToString());
                        result.Entity.Name = "Observation";
                        result.SubType = dr[3].ToString()!;
                        result.FieldName = "Comment";
                        result.SearchText =
                            TextUtils.GetSubstring(dr[0].ToString()!, 0, DataConnection.SearchTextLength, true);

                        results.Add(result);
                    }
                }
            }
            
            return results;
        }
        
        public bool InsertObservation(Observation obs)
        {
            var rtnValue = false;

            var sql = "INSERT INTO Observation (Comment, CreationDate, StartDate, EndDate, CommentTypeId, AuthorId) " +
                "VALUES(:comment, CURRENT_DATE, :startDate, :endDate, :commentTypeId, :authorId) ";

            using (var connection = _db.CreateConnection())
            {
                connection.Open();

                using (IDbCommand command = connection.CreateCommand())
                {
                    command.CommandText = sql;
                    command.AddParameter(":comment", obs.Comment);
                    command.AddParameter(":startDate", obs.StartDate);
                    command.AddParameter(":endDate", obs.EndDate);
                    command.AddParameter(":commentTypeId", obs.CommentType!.Id);
                    command.AddParameter(":authorId", obs.Author!.Id);

                    rtnValue = (command.ExecuteNonQuery() == 1);
                }
            }

            return rtnValue;
        }

        public bool Insert(Observation observation)
        {
            try
            {
                using (IDbConnection db = _db.CreateConnection())
                {
                    string sqlQuery = "INSERT INTO Observation (Comment, CreationDate, StartDate, EndDate, CommentTypeId, AuthorId) " +
                        "VALUES(@Comment, CURRENT_DATE, @StartDate, @EndDate, @CommentTypeId, @AuthorId);";

                    return (db.Execute(sqlQuery, observation) == 1);
                }
            }
            catch
            {
                return false;
            }
        }
        
        public bool UpdateObservation(Observation observation)
        {
            try
            {
                using (IDbConnection db = _db.CreateConnection())
                {
                    string sqlQuery =
                        "UPDATE Observation SET CreationDate = @CreationDate, Comment = @Comment, CommentTypeId = @CommentTypeId, AuthorId = @AuthorId " +
                        "WHERE Id = @Id;";

                    return (db.Execute(sqlQuery, observation) == 1);
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
