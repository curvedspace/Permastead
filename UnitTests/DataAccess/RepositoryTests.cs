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

    private static Plant NewPlant(string code, string description) => new()
    {
        Code = code, Description = description, Comment = "Grows well", Family = "", Url = "", Tags = "veg",
        StartDate = DateTime.Today, EndDate = DateTime.MaxValue, Author = new Person { Id = 1 },
    };

    [Fact]
    public void Plants_InsertUpdateSearchAndTags()
    {
        var plants = new PlantRepository(_db.Connections);
        Assert.True(plants.Insert(NewPlant("KALE", "Kale")));

        var saved = Assert.Single(plants.GetPlants());
        saved.Comment = "Frost hardy";
        Assert.True(plants.Update(saved));

        Assert.Equal("Frost hardy", plants.GetPlantFromId(saved.Id).Comment);
        Assert.Single(plants.GetSearchResults("frost"));
        Assert.Contains(plants.GetAllTags(), t => t.TagText == "veg");
    }

    [Fact]
    public void Plants_DeletedToday_DisappearsImmediately()
    {
        var plants = new PlantRepository(_db.Connections);
        Assert.True(plants.Insert(NewPlant("KALE", "Kale")));
        Assert.True(plants.Insert(NewPlant("LEEK", "Leek")));

        // what PlantService.DeleteRecord does
        var kale = plants.GetPlants().Single(p => p.Code == "KALE");
        kale.EndDate = DateTime.Now;
        Assert.True(plants.Update(kale));

        Assert.Equal("Leek", Assert.Single(plants.GetPlants()).Description);
        Assert.Empty(plants.GetSearchResults("kale"));
    }

    [Fact]
    public void Plants_WithStarters_OnlyListsPlantsWithCurrentSeedPackets()
    {
        var plants = new PlantRepository(_db.Connections);
        Assert.True(plants.Insert(NewPlant("KALE", "Kale")));
        Assert.True(plants.Insert(NewPlant("LEEK", "Leek")));
        var kale = plants.GetPlants().Single(p => p.Code == "KALE");

        using (var connection = _db.Connections.CreateConnection())
            connection.Execute("INSERT INTO SeedPacket (Description, PlantId, StartDate, EndDate) VALUES ('Kale seeds', @PlantId, @Today, @Later)",
                new { PlantId = kale.Id, Today = DateTime.Today, Later = DateTime.Today.AddYears(1) });

        Assert.Equal("Kale", Assert.Single(plants.GetPlantsWithStarters()).Description);
    }

    [Fact]
    public void SeedPackets_ListedOnceWithCorrectStarterTypeExchangeAndPlantedFlag()
    {
        var plants = new PlantRepository(_db.Connections);
        Assert.True(plants.Insert(NewPlant("KALE", "Kale")));
        var kale = Assert.Single(plants.GetPlants());

        using (var connection = _db.Connections.CreateConnection())
            connection.Execute(
                "INSERT INTO Vendor (Id, Code, Description, StartDate) VALUES (1, 'V', 'Seed Co', CURRENT_DATE);" +
                "INSERT INTO Seasonality (Id, Code, Description, StartDate) VALUES (1, 'A', 'Annual', CURRENT_DATE);" +
                // several starter types: queries missing the StarterType join returned one row per type
                "INSERT INTO StarterType (Id, Code, Description, StartDate) VALUES (1, 'SEED', 'Seed', CURRENT_DATE);" +
                "INSERT INTO StarterType (Id, Code, Description, StartDate) VALUES (2, 'CUT', 'Cutting', CURRENT_DATE);" +
                "INSERT INTO StarterType (Id, Code, Description, StartDate) VALUES (3, 'BULB', 'Bulb', CURRENT_DATE);");

        var packets = new SeedPacketRepository(_db.Connections);
        var packet = new SeedPacket { Code = "KALE1", Description = "Kale seeds", Exchange = true, Author = new Person { Id = 1 } };
        packet.Plant = kale;
        packet.Vendor.Id = 1;
        packet.Seasonality!.Id = 1;
        packet.StarterType!.Id = 2;
        Assert.True(packets.Insert(packet));

        var byDescription = Assert.Single(packets.GetAllByDescription());
        Assert.Single(packets.GetAllByPlant());
        Assert.Single(packets.GetAllForPlant(kale.Id));
        Assert.True(byDescription.Exchange);
        Assert.False(byDescription.IsPlanted);

        var fromId = packets.GetFromId(byDescription.Id)!;
        Assert.Equal("Cutting", fromId.StarterType!.Description);

        using (var connection = _db.Connections.CreateConnection())
            connection.Execute("INSERT INTO Planting (Description, SeedPacketId, StartDate, EndDate) VALUES ('Kale row', @Id, @Today, @Later)",
                new { byDescription.Id, Today = DateTime.Today, Later = DateTime.Today.AddMonths(3) });

        Assert.True(Assert.Single(packets.GetAllByDescription()).IsPlanted);

        var obs = new SeedPacketObservation { SeedPacket = fromId, Comment = "Good germination", CommentType = new CommentType { Id = 8 }, Author = new Person { Id = 1 } };
        Assert.True(packets.InsertSeedPacketObservation(obs));
        Assert.Equal("Good germination", Assert.Single(packets.GetAllObservationsForSeedPacket(fromId.Id)).Comment);
    }

    [Fact]
    public void Plantings_RoundTripFlagsUpdateObservationsAndDelete()
    {
        using (var connection = _db.Connections.CreateConnection())
            connection.Execute(
                "INSERT INTO Plant (Id, Code, Description, StartDate, AuthorId) VALUES (1, 'KALE', 'Kale', CURRENT_DATE, 1);" +
                "INSERT INTO Vendor (Id, Code, Description, StartDate) VALUES (1, 'V', 'Seed Co', CURRENT_DATE);" +
                "INSERT INTO Seasonality (Id, Code, Description, StartDate) VALUES (1, 'A', 'Annual', CURRENT_DATE);" +
                "INSERT INTO SeedPacket (Id, Description, PlantId, VendorId, SeasonalityId, AuthorId, DaysToHarvest, StartDate) VALUES (1, 'Kale seeds', 1, 1, 1, 1, 60, CURRENT_DATE);" +
                "INSERT INTO GardenBed (Id, Code, Description, StartDate) VALUES (1, 'N', 'North bed', CURRENT_DATE);" +
                "INSERT INTO PlantingState (Id, Code, Description, StartDate) VALUES (1, 'GROW', 'Growing', CURRENT_DATE);");

        var plantings = new PlantingsRepository(_db.Connections);
        var planting = new Planting { Description = "Kale row", StartDate = DateTime.Today, EndDate = DateTime.MaxValue, IsStaged = true };
        planting.Plant.Id = 1;
        planting.SeedPacket.Id = 1;
        planting.Bed.Id = 1;
        planting.State.Id = 1;
        planting.Author = new Person { Id = 1 };
        Assert.True(plantings.Insert(planting));

        var saved = Assert.Single(plantings.GetAllPlantings());
        Assert.True(saved.IsStaged);
        Assert.False(saved.IsPlanted);
        Assert.Equal("North bed", saved.Bed.Description);

        saved.IsPlanted = true;
        saved.Author = new Person { Id = 1 };
        Assert.True(plantings.Update(saved));
        Assert.True(plantings.GetPlantingFromId(saved.Id).IsPlanted);
        Assert.Single(plantings.GetAllForPlant(1));

        var obs = new PlantingObservation { Planting = saved, Comment = "Sprouted", CommentType = new CommentType { Id = 8 }, Author = new Person { Id = 1 } };
        Assert.True(plantings.InsertPlantingObservation(obs));
        var savedObs = Assert.Single(plantings.GetAllObservationsForPlanting(saved.Id));

        Assert.True(plantings.UpdatePlantingObservation(new Observation { Id = savedObs.Id, Comment = "Sprouted well" }));
        Assert.Equal("Sprouted well", Assert.Single(plantings.GetAllPlantingObservations()).Comment);
        Assert.Equal("Sprouted well", plantings.GetObservationById(savedObs.Id).Comment);

        Assert.True(plantings.Delete(saved));
        Assert.Empty(plantings.GetAllPlantings());
    }

    private static T Obs<T>(T obs, string comment) where T : class
    {
        // all the observation types share these members
        dynamic d = obs;
        d.Comment = comment;
        d.CommentType = new CommentType { Id = 8 };
        d.Author = new Person { Id = 1 };
        return obs;
    }

    [Fact]
    public void People_RoundTripSearchTagsAndObservationEdit()
    {
        var people = new PersonRepository(_db.Connections);
        Assert.True(people.Insert(new Person { FirstName = "Sean", LastName = "O'Brien", Company = "Farm Co", OnSite = true, Tags = "neighbour", Comment = "", StartDate = DateTime.Today, EndDate = DateTime.MaxValue }));

        var sean = people.GetAll().Single(p => p.LastName == "O'Brien");
        Assert.True(sean.OnSite);
        Assert.Contains(people.GetAll(onsiteOnly: true), p => p.Id == sean.Id);
        Assert.Contains("Farm Co", people.GetAllCompanies());
        Assert.Contains(people.GetAllTags(), t => t.TagText == "neighbour");
        Assert.Contains(people.GetSearchResults("o'brien"), r => r.Entity.Id == sean.Id);

        Assert.True(people.InsertPersonObservation(Obs(new PersonObservation { Person = sean }, "Met at market")));
        var obs = Assert.Single(people.GetAllObservationsForPerson(sean.Id));
        Assert.True(people.UpdatePersonObservation(new Observation { Id = obs.Id, Comment = "Met at the market" }));
        Assert.Equal("Met at the market", people.GetObservationById(obs.Id).Comment);
        Assert.Single(people.GetAllPersonObservations());
    }

    [Fact]
    public void Inventory_RoundTripForSaleTypesAndObservationEdit()
    {
        var inventory = new InventoryRepository(_db.Connections);
        var item = new Inventory { Description = "Wheelbarrow", InventoryGroup = "Tools", InventoryType = "Hand tool", Brand = "Acme", Room = "Shed", Notes = "", Quantity = 1, ForSale = true, Author = new Person { Id = 1 } };
        Assert.True(inventory.Insert(item));

        var saved = Assert.Single(inventory.GetAll());
        Assert.True(saved.ForSale);
        Assert.True(inventory.GetInventoryFromId(saved.Id).ForSale);
        Assert.Equal(new[] { "Hand tool" }, inventory.GetAllTypes());
        Assert.Equal(new[] { "Acme" }, inventory.GetAllBrands());

        saved.Author = new Person { Id = 1 };
        saved.Quantity = 2;
        Assert.True(inventory.Update(saved));

        Assert.True(inventory.InsertInventoryObservation(Obs(new InventoryObservation { Inventory = saved }, "Tyre flat")));
        var obs = Assert.Single(inventory.GetAllObservationsForInventoryItem(saved.Id));
        Assert.True(inventory.UpdateInventoryObservation(new Observation { Id = obs.Id, Comment = "Tyre fixed" }));
        Assert.Equal("Tyre fixed", inventory.GetObservationById(obs.Id).Comment);
    }

    [Fact]
    public void Animals_RoundTripIsPetAndObservationEdit()
    {
        using (var connection = _db.Connections.CreateConnection())
            connection.Execute("INSERT INTO AnimalType (Id, Code, Description, StartDate) VALUES (1, 'HEN', 'Chicken', CURRENT_DATE);");

        var animals = new AnimalRepository(_db.Connections);
        var hen = new Animal { Name = "Henrietta", NickName = "Hen", Breed = "Orpington", IsPet = true, Comment = "", Birthday = DateTime.Today.AddYears(-1), StartDate = DateTime.Today, EndDate = DateTime.MaxValue, Author = new Person { Id = 1 } };
        hen.Type.Id = 1;
        Assert.True(animals.Insert(hen));

        var saved = Assert.Single(animals.GetAll());
        Assert.True(saved.IsPet);

        saved.Author = new Person { Id = 1 };
        saved.Breed = "Buff Orpington";
        Assert.True(animals.Update(saved));

        Assert.True(animals.InsertAnimalObservation(Obs(new AnimalObservation { Animal = saved }, "Laying well")));
        var obs = Assert.Single(animals.GetAllObservationsForAnimal(saved.Id));
        Assert.True(animals.UpdateAnimalObservation(new Observation { Id = obs.Id, Comment = "Laying daily" }));
        Assert.Equal("Laying daily", animals.GetObservationById(obs.Id).Comment);
    }

    [Fact]
    public void SeedPacketAndPreservation_ObservationEditsSave()
    {
        // these updates used to bind :id/:comment against @Id/@Comment, which SQLite rejects
        using (var connection = _db.Connections.CreateConnection())
            connection.Execute(
                "INSERT INTO SeedPacketObservation (Id, SeedPacketId, Comment, StartDate) VALUES (1, 1, 'old', CURRENT_DATE);" +
                "INSERT INTO PreservationObservation (Id, PreservationId, Comment, StartDate) VALUES (1, 1, 'old', CURRENT_DATE);");

        Assert.True(new SeedPacketRepository(_db.Connections).UpdateSeedPacketObservation(new Observation { Id = 1, Comment = "new" }));
        Assert.True(new PreservationRepository(_db.Connections).UpdatePreservationObservation(new Observation { Id = 1, Comment = "new" }));
    }

    [Fact]
    public void Observations_YearInReviewMatchesOnlyThatYear()
    {
        var observations = new ObservationRepository(_db.Connections);
        Assert.Equal(DateTime.Today, observations.GetEarliestObservationDate());

        using (var connection = _db.Connections.CreateConnection())
            connection.Execute("INSERT INTO CommentType (Id, Code, Description, StartDate) VALUES (20, 'YIR', 'Year In Review', CURRENT_DATE);");

        foreach (var year in new[] { 1970, 2024, 2025 })
        {
            var yir = new Observation { Comment = $"Review {year}", StartDate = new DateTime(year, 1, 1), EndDate = new DateTime(year, 12, 31), CommentType = new CommentType { Id = 20 }, Author = new Person { Id = 1 } };
            Assert.True(observations.InsertObservation(yir));
        }

        Assert.Equal("Review 2024", observations.GetYearInReviewObservation(2024).Comment);
        Assert.Equal("Review 1970", observations.GetYearInReviewObservation(1970).Comment);
        Assert.Null(observations.GetYearInReviewObservation(2023));

        var general = Assert.Single(observations.GetObservations(), o => o.Comment == "Review 2025");
        Assert.True(observations.UpdateObservation(new Observation { Id = general.Id, Comment = "Edited", CreationDate = DateTime.Today, CommentType = new CommentType { Id = 20 }, Author = new Person { Id = 1 } }));
        Assert.Equal("Edited", observations.GetObservationById(general.Id).Comment);
        Assert.Contains(observations.GetSearchResults("edited"), r => r.Entity.Id == general.Id);
    }

    [Fact]
    public void DeleteDatabase_ThenRecreate_CanWrite()
    {
        // The app already has a pooled connection to the file (the constructor seeded data).
        // Migrating server -> local deletes and recreates the file; without clearing the pool
        // SQLite failed with "attempt to write a readonly database".
        global::DataAccess.Local.HomesteaderRepository.DeleteDatabase(_db.Path);
        Assert.False(System.IO.File.Exists(_db.Path));

        global::DataAccess.Local.HomesteaderRepository.CreateSchema(_db.Connections);

        Assert.True(new SettingsRepository(_db.Connections).Insert("HNAME", "Fresh start"));
    }

    public void Dispose() => _db.Dispose();
}
