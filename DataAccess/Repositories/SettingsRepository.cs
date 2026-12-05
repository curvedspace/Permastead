using DataAccess.Infrastructure;

using System;
using System.Collections.Generic;
using System.Data;
using System.Text;


namespace DataAccess.Repositories;

public class SettingsRepository
{
    private readonly IDbConnectionFactory _db;

    public SettingsRepository(IDbConnectionFactory db) => _db = db;


    public Dictionary<string, string> GetAll()
    {
        var rtnDict = new Dictionary<string, string>();
        
        try
        {
            string sqlQuery = "SELECT Code, Description FROM Settings;";
            
            using (IDbConnection connection = _db.CreateConnection())
            {
                connection.Open();

                using (IDbCommand command = connection.CreateCommand())
                {
                    command.CommandText = sqlQuery;
                    var dr = command.ExecuteReader();

                    while (dr.Read())
                    {
                        var code = dr[0].ToString();
                        var description = dr[1].ToString();

                        if (!string.IsNullOrEmpty(code))
                        {
                            rtnDict.Add(code, description!.ToString());
                        }
                        
                    }
                }
            }

            return rtnDict;
        }
        catch
        {
            return new Dictionary<string, string>();
        }
    }

    public bool Insert(string code, string description)
    {
        try
        {
            string sqlQuery = "INSERT INTO Settings (Code, Description, CreationDate, LastUpdated) " +
                              "VALUES(@Code, @Description, CURRENT_DATE,CURRENT_DATE);";

            using (IDbConnection connection = _db.CreateConnection())
            {
                connection.Open();

                using (IDbCommand command = connection.CreateCommand())
                {
                    command.CommandText = sqlQuery;
                    command.AddParameter("@Code", code);
                    command.AddParameter("@Description", description);

                    return (command.ExecuteNonQuery() == 1);

                }
            }
        }
        catch
        {
            return false;
        }
    }
    
    public bool Update(string code, string description)
    {
        try
        {
            
            if (code != null && description != null)
            {
                using (IDbConnection db = _db.CreateConnection())
                {
                    string sqlQuery =
                        "UPDATE Settings SET Description = @Description, LastUpdated = CURRENT_DATE " +
                        "WHERE Code = @Code;";
                    
                    db.Open();
                    using (IDbCommand command = db.CreateCommand())
                    {
                        command.CommandText = sqlQuery;
                        command.AddParameter("@Code", code);
                        command.AddParameter("@Description", description);
            
                        return (command.ExecuteNonQuery() == 1);
                    }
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
}
