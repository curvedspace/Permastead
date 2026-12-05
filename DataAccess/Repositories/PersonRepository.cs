
using System.Data;
using Common;
using Dapper;

using Models;
using DataAccess.Infrastructure;

namespace DataAccess.Repositories
{
    public class PersonRepository
    {
        private readonly IDbConnectionFactory _db;

        public PersonRepository(IDbConnectionFactory db) => _db = db;

        // An empty date keeps the model's default (e.g. no end date) instead of failing the whole list.
        private static DateTime ReadDate(object value, DateTime fallback) =>
            value == DBNull.Value || string.IsNullOrEmpty(value.ToString()) ? fallback : Convert.ToDateTime(value.ToString());

        public List<Person> GetAll(bool onsiteOnly = false)
        {
            var rtnList = new List<Person>();
            
            try
            {
                using (IDbConnection db = _db.CreateConnection())
                {
                    string sqlQuery =
                        "SELECT p.Id, p.FirstName, p.LastName, p.CreationDate, p.StartDate, p.EndDate, p.Company, p.Email, p.Phone, p.OnSite, p.Address, p.Comment, p.Tags FROM Person p ORDER BY LastName;";

                    if (onsiteOnly)
                        sqlQuery =
                            "SELECT p.Id, p.FirstName, p.LastName, p.CreationDate, p.StartDate, p.EndDate, p.Company, p.Email, p.Phone, p.OnSite, p.Address, p.Comment, p.Tags FROM Person p WHERE OnSite is true ORDER BY LastName";

                    db.Open();

                    using (IDbCommand command = db.CreateCommand())
                    {
                        command.CommandText = sqlQuery;

                        var dr = command.ExecuteReader();

                        while (dr.Read())
                        {
                            var person = new Person();

                            person.Id = Convert.ToInt64(dr[0].ToString());
                            person.FirstName = dr[1].ToString();
                            person.LastName = dr[2].ToString();
                            person.CreationDate = ReadDate(dr[3], person.CreationDate);
                            person.StartDate = ReadDate(dr[4], person.StartDate);
                            person.EndDate = ReadDate(dr[5], DateTime.MaxValue);
                            person.Company = dr[6].ToString();
                            person.Email = dr[7].ToString();
                            person.Phone = dr[8].ToString();

                            if (string.IsNullOrEmpty(dr[9].ToString()))
                            {
                                person.OnSite = false;
                            }
                            else
                            {
                                person.OnSite = Convert.ToBoolean(dr[9]);
                            }

                            person.Address = dr[10].ToString();
                            person.Comment = dr[11].ToString();

                            var tagText = dr[12].ToString()!.Trim();

                            if (tagText != null && tagText.Length > 0)
                            {
                                person.Tags = tagText.Trim();
                                person.TagList = tagText.Split(' ').ToList();
                            }

                            rtnList.Add(person);
                        }
                    }
                }
                
                return rtnList;
            }
            catch
            {
                return new List<Person>();
            }
        }

        public List<string> GetAllCompanies()
        {
            try
            {
                using (IDbConnection db = _db.CreateConnection())
                {
                    string sqlQuery = "SELECT DISTINCT p.Company FROM Person p WHERE p.Company != '' ORDER BY Company;";

                    return db.Query<string>(sqlQuery).ToList();
                }
            }
            catch
            {
                return new List<string>();
            }
        }
        
        public List<SearchResult> GetSearchResults(string searchText)
        {
            var results = new List<SearchResult>();

            var sql = "SELECT i.Id, (i.firstname || ' ' || i.lastname) as Description, " +
                      "i.CreationDate, i.EndDate  " +
                      "FROM Person i " +
                      "WHERE lower(i.firstname) LIKE @pattern OR lower(i.lastname) LIKE @pattern " +
                      "ORDER BY i.CreationDate DESC";

            using (IDbConnection connection = _db.CreateConnection())
            {
                connection.Open();

                using (IDbCommand command = connection.CreateCommand())
                {
                    command.CommandText = sql;
                    command.AddParameter("@pattern", DbCommandExtensions.ContainsPattern(searchText));
                    var dr = command.ExecuteReader();

                    while (dr.Read())
                    {
                        var result = new SearchResult();
                        result.AsOfDate = Convert.ToDateTime(dr[2].ToString());
                        result.IsCurrent = true;
                        result.Entity.Id = Convert.ToInt64(dr[0].ToString());
                        result.Entity.Name = "Person";
                        result.SubType = "Name";
                        result.FieldName = "Name";
                        result.SearchText = TextUtils.GetSubstring(dr[1].ToString()!, 0, DataConnection.SearchTextLength, true);

                        results.Add(result);
                    }
                }
            }

            return results;

        }
        
        public List<TagData> GetAllTags()
        {
            var tags = new List<TagData>();
            var sql = "SELECT p.tags " +
                      "FROM Person p  " + 
                      "WHERE (p.EndDate is null OR p.EndDate > CURRENT_DATE+1) ";

            var stringTags = new List<string>();
            
            using (IDbConnection connection = _db.CreateConnection())
            {
                connection.Open();

                using (IDbCommand command = connection.CreateCommand())
                {
                    command.CommandText = sql;
                    var dr = command.ExecuteReader();

                    
                    while (dr.Read())
                    {
                        if (dr[0].ToString()! != "")
                        {
                            var currentTags = dr[0].ToString()!.Trim().Split(' ').ToList();
                            foreach (var tagData in currentTags)
                            {
                                if (!stringTags.Contains(tagData))
                                {
                                    stringTags.Add(tagData);
                                }
                            }
                        }
                    }
                }

                foreach (var stringTag in stringTags)
                {
                    var td = new TagData
                    {
                        TagText = stringTag
                    };
                    tags.Add(td);
                }
            }

            return tags;
        }

        public bool Insert(Person person)
        {
            try
            {
                using (IDbConnection db = _db.CreateConnection())
                {
                    string sqlQuery = "INSERT INTO Person (FirstName, LastName, CreationDate, StartDate, EndDate, Company, Email, Phone, OnSite, Address, Tags, Comment) " +
                                      "VALUES(@FirstName,@LastName,CURRENT_DATE,@StartDate,@EndDate,@Company,@Email,@Phone,@OnSite,@Address,@Tags,@Comment);";

                    return (db.Execute(sqlQuery, person) == 1);
                }
            }
            catch
            {
                return false;
            }
        }

        public bool Update(Person person)
        {
            try
            {
                if (person != null)
                {
                    using (IDbConnection db = _db.CreateConnection())
                    {
                        string sqlQuery =
                            "UPDATE Person SET FirstName = @FirstName, StartDate = @StartDate, EndDate = @EndDate, LastName = @LastName, " +
                            "Company = @Company, Email = @Email, Phone = @Phone, OnSite = @OnSite, Address = @Address, Tags = @Tags, Comment = @Comment " +
                            "WHERE Id = @Id;";

                        return (db.Execute(sqlQuery, person) == 1);
                    }
                }
                else
                {
                    return false;
                }
            }
            catch
            {
                return false;
            }
        }
        
        public bool Delete(Person person)
        {
            try
            {
                if (person != null)
                {
                    using (IDbConnection db = _db.CreateConnection())
                    {
                        string sqlQuery = "DELETE FROM Person WHERE Id = @Id;";
                        return (db.Execute(sqlQuery, person) == 1);
                    }
                }
                else
                {
                    return false;
                }
            }
            catch
            {
                return false;
            }
        }

        public Person GetPersonFromId(long id)
        {
            Person person = new Person();

            var sql = "SELECT p.Id, p.FirstName, p.LastName, " +
                      "p.CreationDate, p.StartDate, p.EndDate, p.Company, p.Email, p.Phone, p.OnSite, p.Address, p.Tags, p.Comment " +
                      "FROM Person p  " +
                      "WHERE p.Id = @id ";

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
                        person = new Person();

                        person.Id = Convert.ToInt64(dr[0].ToString());
                        person.FirstName = dr[1].ToString();
                        person.LastName = dr[2].ToString();
                        person.CreationDate = ReadDate(dr[3], person.CreationDate);
                        person.StartDate = ReadDate(dr[4], person.StartDate);
                        person.EndDate = ReadDate(dr[5], DateTime.MaxValue);
                        person.Company = dr[6].ToString();
                        person.Email = dr[7].ToString();
                        person.Phone = dr[8].ToString();

                        if (string.IsNullOrEmpty(dr[9].ToString()))
                        {
                            person.OnSite = false;
                        }
                        else
                        {
                            person.OnSite = Convert.ToBoolean(dr[9]);
                        }
                        
                        person.Address = dr[10].ToString();
                        
                        var tagText = dr[11].ToString()!.Trim();

                        if (tagText != null && tagText.Length > 0)
                        {
                            person.Tags = tagText.Trim();
                            person.TagList = tagText.Split(' ').ToList();
                        }
                        
                        person.Comment = dr[12].ToString();
                    }
                }

                return person;
            }
        }
        
        public List<PersonObservation> GetAllObservationsForPerson(long personId)
        {
            {
                var myObs = new List<PersonObservation>();
                PersonObservation o;

                var sql = "SELECT o.Comment, o.CreationDate, o.StartDate, o.EndDate, o.CommentTypeId, " +
                          "ct.Description, o.AuthorId, p.FirstName, p.LastName, o.Id, o.PersonId, pp.FirstName, pp.LastName " +
                          "FROM PersonObservation o, CommentType ct, Person p, Person pp " +
                          "WHERE ct.Id = o.CommentTypeId " +
                          "AND o.PersonId = pp.Id " +
                          "AND o.PersonId = @Id " +
                          "AND p.Id = o.AuthorId ORDER BY o.Id DESC";

                using (IDbConnection connection = _db.CreateConnection())
                {
                    connection.Open();

                    using (IDbCommand command = connection.CreateCommand())
                    {
                        command.CommandText = sql;
                        command.AddParameter("@Id", personId);
                        
                        var dr = command.ExecuteReader();

                        while (dr.Read())
                        {
                            o = new PersonObservation();
                            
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
                            o.Person.Id = Convert.ToInt64(dr[10].ToString());
                            o.Person.FirstName = dr[11].ToString();
                            o.Person.LastName = dr[12].ToString();
                            
                            o.AsOfDate = o.CreationDate;

                            myObs.Add(o);
                        }
                    }

                    return myObs;
                }
            }
        }
        
        public bool InsertPersonObservation(PersonObservation personObs)
        {
            var rtnValue = false;

            var sql = "INSERT INTO PersonObservation (PersonId, Comment, CreationDate, StartDate, EndDate, CommentTypeId, AuthorId) " +
                      "VALUES(:personId, :comment, CURRENT_DATE, CURRENT_DATE, '9999-12-31', :commentTypeId, :authorId) ";

            using (var connection = _db.CreateConnection())
            {
                connection.Open();

                using (IDbCommand command = connection.CreateCommand())
                {
                    command.CommandText = sql;
                    command.AddParameter(":personId", personObs.PersonId);
                    command.AddParameter(":comment", personObs.Comment);
                    command.AddParameter(":commentTypeId", personObs.CommentType!.Id);
                    command.AddParameter(":authorId", personObs.Author!.Id);

                    rtnValue = (command.ExecuteNonQuery() == 1);
                }
            }

            return rtnValue;
        }
        
        public bool UpdatePersonObservation(Observation obs)
        {
            var sql = "UPDATE PersonObservation SET Comment = @Comment WHERE Id = @Id;";

            using (IDbConnection db = _db.CreateConnection())
            {
                return db.Execute(sql, new { obs.Comment, obs.Id }) == 1;
            }
        }
        
        public List<PersonObservation> GetAllPersonObservations()
        {
            {
                var myObs = new List<PersonObservation>();
                PersonObservation o;

                var sql = "SELECT o.Comment, o.CreationDate, o.StartDate, o.EndDate, o.CommentTypeId, " +
                          "ct.Description, o.AuthorId, p.FirstName, p.LastName, o.Id, o.PersonId, pp.FirstName, pp.LastName " +
                          "FROM PersonObservation o, CommentType ct, Person p, Person pp " +
                          "WHERE ct.Id = o.CommentTypeId " +
                          "AND o.PersonId = pp.Id " +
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
                            o = new PersonObservation();
                            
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
                            o.Person.Id = Convert.ToInt64(dr[10].ToString());
                            o.Person.FirstName = dr[11].ToString();
                            o.Person.LastName = dr[12].ToString();
                            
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
                      "FROM PersonObservation o, CommentType ct, Person p " +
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
}
