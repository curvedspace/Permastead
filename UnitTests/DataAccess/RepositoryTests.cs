using System;
using System.Linq;

using Dapper;

using DataAccess.Repositories;

namespace UnitTests.DataAccess;

/// <summary>
/// Exercises the unified (SQLite + PostgreSQL) repositories against the real SQLite schema.
/// </summary>
public class RepositoryTests : IDisposable
{
    private readonly TempSqliteDatabase _db = new();

    public RepositoryTests()
    {
        // Minimal reference data the repositories join against.
        using var connection = _db.Connections.CreateConnection();
        connection.Execute(
            "INSERT INTO Person (Id, FirstName, LastName, StartDate) VALUES (1, 'Ada', 'Grower', CURRENT_DATE);" +
            "INSERT INTO EventType (Id, Description, StartDate) VALUES (1, 'Holiday', CURRENT_DATE);" +
            "INSERT INTO Frequency (Id, Code, Description, StartDate) VALUES (1, 'Y', 'Yearly', CURRENT_DATE);" +
            "INSERT INTO ToDoType (Id, Description, StartDate) VALUES (1, 'General', CURRENT_DATE);" +
            "INSERT INTO ToDoStatus (Id, Description, StartDate) VALUES (1, 'Open', CURRENT_DATE);" +
            "INSERT INTO ToDoStatus (Id, Description, StartDate) VALUES (2, 'Complete', CURRENT_DATE);" +
            "INSERT INTO HarvestType (Id, Description, StartDate) VALUES (1, 'Material', CURRENT_DATE);" +
            "INSERT INTO MeasurementType (Id, Code, Description, StartDate) VALUES (1, 'KG', 'Kilograms', CURRENT_DATE);" +
            "INSERT INTO PreservationType (Id, Description, StartDate) VALUES (1, 'Canning', CURRENT_DATE);" +
            "INSERT INTO PreservationStatus (Id, Description, StartDate) VALUES (1, 'Stored', CURRENT_DATE);" +
            "INSERT INTO CommentType (Id, Code, Description, StartDate) VALUES (8, 'PRES', 'Preservation', CURRENT_DATE);");
    }

    [Fact]
    public void Settings_InsertUpdateAndRead()
    {
        var settings = new SettingsRepository(_db.Connections);

        Assert.True(settings.Insert("HNAME", "My Homestead"));
        Assert.True(settings.Update("HNAME", "Hillside Farm"));

        Assert.Equal("Hillside Farm", settings.GetAll()["HNAME"]);
    }

    [Fact]
    public void LookupRepositories_InsertAndRead()
    {
        var commentTypes = new CommentTypeRepository(_db.Connections);
        Assert.True(commentTypes.Insert(new CommentType { Code = "GEN", Description = "General" }));
        Assert.Contains(commentTypes.GetAll(), c => c.Description == "General");

        var bedTypes = new GardenBedTypeRepository(_db.Connections);
        Assert.True(bedTypes.Insert(new GardenBedType { Code = "RAISED", Description = "Raised bed" }));
        Assert.Contains(bedTypes.GetAll(), b => b.Description == "Raised bed");

        var eventTypes = new AnEventTypeRepository(_db.Connections);
        Assert.True(eventTypes.Insert(new AnEventType { Description = "Birthday", StartDate = DateTime.Today }));
        Assert.Contains(eventTypes.GetAll(), e => e.Description == "Birthday");
    }

    [Fact]
    public void Events_RoundTrip_ReadsToDoTriggerFromSqliteInteger()
    {
        var events = new AnEventRepository(_db.Connections);
        var anEvent = new AnEvent
        {
            Description = "Spring equinox",
            ToDoTrigger = true,
            StartDate = DateTime.Today,
            EventStartDate = DateTime.Today,
            EventEndDate = DateTime.Today,
            LastTriggerDate = DateTime.Today,
        };
        anEvent.AnEventType.Id = 1;
        anEvent.Assigner.Id = 1;
        anEvent.Assignee.Id = 1;
        anEvent.Frequency.Id = 1;

        Assert.True(events.Insert(anEvent));

        var saved = Assert.Single(events.GetAll());
        Assert.True(saved.ToDoTrigger);
        Assert.Equal("Holiday", saved.AnEventType.Description);
        Assert.Single(events.GetSearchResults("equinox"));
    }

    [Fact]
    public void Procedures_RoundTrip_GetFromIdAndSoftDelete()
    {
        var procedures = new ProceduresRepository(_db.Connections);
        var sop = new StandardOperatingProcedure { Category = "Garden", Name = "Compost", Content = "Turn weekly" };
        sop.Author = new Person { Id = 1 };

        Assert.True(procedures.Insert(sop));
        var saved = Assert.Single(procedures.GetAll());

        Assert.Equal("Compost", procedures.GetFromId(saved.Id).Name);

        // Deleting sets the end date; this used to target the PostgreSQL connection string in local mode.
        saved.EndDate = DateTime.Today;
        Assert.True(procedures.Delete(saved));
        Assert.False(procedures.GetFromId(saved.Id).IsCurrent());
    }

    [Fact]
    public void ToDos_RoundTrip()
    {
        var todos = new ToDoRepository(_db.Connections);
        var todo = new ToDo { Description = "Water seedlings", StartDate = DateTime.Today, DueDate = DateTime.Today.AddDays(1) };
        todo.ToDoType.Id = 1;
        todo.ToDoStatus.Id = 1;
        todo.ToDoStatus.Description = "Open";
        todo.Assigner.Id = 1;
        todo.Assignee.Id = 1;

        Assert.True(todos.Insert(todo));

        var saved = Assert.Single(todos.GetAllToDos());
        Assert.Equal("Water seedlings", todos.GetToDoFromId(saved.Id).Description);
        Assert.Single(todos.GetActiveToDos());
        Assert.Single(todos.GetUpcomingToDos(7));
        Assert.True(todos.DoesToDoExist("Water seedlings"));
        Assert.Single(todos.GetSearchResults("seedlings"));
    }

    [Fact]
    public void Harvests_MaterialHarvestIsListed_EvenWithNoAnimals()
    {
        var harvests = new HarvestRepository(_db.Connections);
        var harvest = new Harvest { Description = "Wood chips", Measurement = 20, Comment = "", HarvestDate = DateTime.Today };
        harvest.HarvestType = new HarvestType { Id = 1, Description = "Material" };
        harvest.Units.Id = 1;
        harvest.Author = new Person { Id = 1 };

        Assert.True(harvests.Insert(harvest));

        var saved = Assert.Single(harvests.GetAll());
        Assert.Equal("Wood chips", saved.Description);
    }

    [Fact]
    public void Preservations_RoundTrip_WithoutHarvestAndWithObservation()
    {
        var preservations = new PreservationRepository(_db.Connections);
        var item = new FoodPreservation { Name = "Pickled beets", Measurement = 6, Comment = "", StartDate = DateTime.Today };
        item.PreservationType!.Id = 1;
        item.PreservationStatus!.Id = 1;
        item.Units.Id = 1;
        item.Author = new Person { Id = 1 };

        Assert.True(preservations.Insert(item));

        // no harvest is linked, so the "Unavailable" branch of the query returns it
        var saved = Assert.Single(preservations.GetAll());
        Assert.Equal("Pickled beets", saved.Name);
        Assert.Equal("Stored", saved.PreservationStatus!.Description);

        saved.Comment = "Tasty";
        Assert.True(preservations.Update(saved));

        var obs = new FoodPreservationObservation("Lid sealed") { FoodPreservation = saved, CommentType = new CommentType { Id = 8 }, Author = new Person { Id = 1 } };
        Assert.True(preservations.InsertPreservationObservation(obs));
        Assert.Equal("Lid sealed", Assert.Single(preservations.GetAllObservationsForPreservation(saved.Id)).Comment);
        Assert.Single(preservations.GetAllPreservationObservations());
    }

    [Fact]
    public void Quotes_RandomQuoteSkipsEndedQuotesAndIncludesOpenEnded()
    {
        var quotes = new QuoteRepository(_db.Connections);
        Assert.True(quotes.Insert(new Quote { Description = "Old", AuthorName = "A", StartDate = DateTime.Today.AddYears(-2), EndDate = DateTime.Today.AddYears(-1) }));

        using (var connection = _db.Connections.CreateConnection())
            connection.Execute("INSERT INTO Quote (Description, AuthorName, StartDate, EndDate) VALUES ('Open', 'B', CURRENT_DATE, NULL);");

        for (var i = 0; i < 10; i++)
            Assert.Equal("Open", quotes.GetRandomQuote().Description);

        Assert.Equal(2, quotes.GetAll().Rows.Count);
    }

    [Fact]
    public void GardenBeds_InsertUpdateAndGetFromId()
    {
        var beds = new GardenBedRepository(_db.Connections);
        var bed = new GardenBed { Code = "NORTH", Description = "North bed", PermacultureZone = 1, StartDate = DateTime.Today, EndDate = DateTime.MaxValue };
        bed.Author = new Person { Id = 1 };

        Assert.True(beds.Insert(bed));

        var saved = Assert.Single(beds.GetAll());
        saved.Author = new Person { Id = 1 };
        saved.Description = "North raised bed";
        Assert.True(beds.Update(saved));

        Assert.Equal("North raised bed", beds.GetFromId(saved.Id).Description);
    }

    [Fact]
    public void Images_SaveStoresBlobAndReturnsNewId()
    {
        // 1x1 transparent PNG
        var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNkYAAAAAYAAjCB0C8AAAAASUVORK5CYII=");
        var file = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"permastead-test-{Guid.NewGuid():N}.png");
        System.IO.File.WriteAllBytes(file, png);

        try
        {
            var images = new ImageStoreRepository(_db.Connections);

            var first = images.SaveImage(file);
            var second = images.SaveImage(file);

            Assert.NotNull(first);
            Assert.True(first!.Id > 0);
            Assert.True(second!.Id > first.Id);

            using var connection = _db.Connections.CreateConnection();
            Assert.Equal(png, connection.ExecuteScalar<byte[]>("SELECT ImageBlob FROM ImageStore WHERE Id = @Id", new { second.Id }));

            Assert.Null(images.SaveImage(file + ".missing"));
        }
        finally
        {
            System.IO.File.Delete(file);
        }
    }

    public void Dispose() => _db.Dispose();
}
