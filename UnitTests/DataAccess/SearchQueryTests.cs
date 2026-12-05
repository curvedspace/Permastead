using System;
using System.IO;

using Microsoft.Data.Sqlite;

namespace UnitTests.DataAccess;

/// <summary>
/// Regression tests for the search queries: user text must be bound as a parameter,
/// never concatenated into SQL.
/// </summary>
public class SearchQueryTests : IDisposable
{
    private readonly string _dbPath;
    private readonly string _connectionString;

    public SearchQueryTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"permastead-test-{Guid.NewGuid():N}.db");
        _connectionString = $"Data Source={_dbPath}";

        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            "CREATE TABLE Person (Id INTEGER PRIMARY KEY, FirstName TEXT, LastName TEXT, CreationDate TEXT, EndDate TEXT);" +
            "INSERT INTO Person (FirstName, LastName, CreationDate) VALUES ('Sean', 'O''Brien', '2025-01-01');" +
            "INSERT INTO Person (FirstName, LastName, CreationDate) VALUES ('Jane', 'Smith', '2025-01-02');" +
            "CREATE TABLE Observation (Id INTEGER PRIMARY KEY, Comment TEXT, CreationDate TEXT);" +
            "INSERT INTO Observation (Comment, CreationDate) VALUES ('Don''t water the beans today', '2025-06-01');" +
            "INSERT INTO Observation (Comment, CreationDate) VALUES ('Tomatoes are ripening', '2025-06-02');";
        command.ExecuteNonQuery();
    }

    [Fact]
    public void PersonSearch_WithApostrophe_FindsMatch()
    {
        var results = new global::DataAccess.Repositories.PersonRepository(new global::DataAccess.Infrastructure.SqliteConnectionFactory(_connectionString)).GetSearchResults("o'brien");

        Assert.Single(results);
        Assert.Contains("O'Brien", results[0].SearchText);
    }

    [Fact]
    public void PersonSearch_WithInjectionAttempt_ReturnsNothing()
    {
        // Before parameterization this closed the string literal and matched every row.
        var results = new global::DataAccess.Repositories.PersonRepository(new global::DataAccess.Infrastructure.SqliteConnectionFactory(_connectionString)).GetSearchResults("zzz' OR '1'='1");

        Assert.Empty(results);
    }

    [Fact]
    public void ObservationSearch_WithApostrophe_FindsMatch()
    {
        // This is the path used by Gaia's "/s <term>" chat command.
        var sb = new global::DataAccess.Repositories.ObservationRepository(new global::DataAccess.Infrastructure.SqliteConnectionFactory(_connectionString)).SearchObservations("Don't");

        var text = sb.ToString();
        Assert.Contains("Don't water the beans", text);
        Assert.DoesNotContain("Tomatoes", text);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (File.Exists(_dbPath)) File.Delete(_dbPath);
    }
}
