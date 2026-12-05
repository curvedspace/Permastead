using System;
using System.Linq;
using System.Threading.Tasks;

using DataAccess.Infrastructure;

namespace UnitTests.DataAccess;

/// <summary>
/// Runs every code-table definition against the real SQLite schema, so a wrong table or
/// column name in <see cref="CodeTables"/> fails here rather than silently in the app.
/// </summary>
public class CodeTableRepositoryTests : IDisposable
{
    private readonly TempSqliteDatabase _db = new();

    [Fact] public void AnimalTypes_RoundTrip() => AssertRoundTrip(CodeTables.AnimalTypes(_db.Connections), canUpdate: true);
    [Fact] public void FeedSources_RoundTrip() => AssertRoundTrip(CodeTables.FeedSources(_db.Connections), canUpdate: false);
    [Fact] public void Frequencies_RoundTrip() => AssertRoundTrip(CodeTables.Frequencies(_db.Connections), canUpdate: false);
    [Fact] public void HarvestTypes_RoundTrip() => AssertRoundTrip(CodeTables.HarvestTypes(_db.Connections), canUpdate: true);
    [Fact] public void InventoryGroups_RoundTrip() => AssertRoundTrip(CodeTables.InventoryGroups(_db.Connections), canUpdate: true);
    [Fact] public void InventoryTypes_RoundTrip() => AssertRoundTrip(CodeTables.InventoryTypes(_db.Connections), canUpdate: true);
    [Fact] public void MeasurementUnits_RoundTrip() => AssertRoundTrip(CodeTables.MeasurementUnits(_db.Connections), canUpdate: true);
    [Fact] public void PlantingStates_RoundTrip() => AssertRoundTrip(CodeTables.PlantingStates(_db.Connections), canUpdate: false);
    [Fact] public void PreservationStatuses_RoundTrip() => AssertRoundTrip(CodeTables.PreservationStatuses(_db.Connections), canUpdate: false);
    [Fact] public void PreservationTypes_RoundTrip() => AssertRoundTrip(CodeTables.PreservationTypes(_db.Connections), canUpdate: true);
    [Fact] public void Seasonalities_RoundTrip() => AssertRoundTrip(CodeTables.Seasonalities(_db.Connections), canUpdate: false);
    [Fact] public void StarterTypes_RoundTrip() => AssertRoundTrip(CodeTables.StarterTypes(_db.Connections), canUpdate: false);
    [Fact] public void ToDoStatuses_RoundTrip() => AssertRoundTrip(CodeTables.ToDoStatuses(_db.Connections), canUpdate: false);
    [Fact] public void ToDoTypes_RoundTrip() => AssertRoundTrip(CodeTables.ToDoTypes(_db.Connections), canUpdate: false);
    [Fact] public void Vendors_RoundTrip() => AssertRoundTrip(CodeTables.Vendors(_db.Connections), canUpdate: true);

    [Fact]
    public void Vendor_UpdatePersistsRating()
    {
        var vendors = CodeTables.Vendors(_db.Connections);
        Assert.True(vendors.Insert(new Vendor { Code = "V1", Description = "Seed Co", Rating = 3 }));

        var saved = vendors.GetAll().Single();
        saved.Rating = 5;
        Assert.True(vendors.Update(saved));

        Assert.Equal(5, vendors.GetById(saved.Id)!.Rating);
        Assert.Equal("Seed Co", vendors.GetByCode("V1")!.Description);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsInsertedRowsOrderedByDescription()
    {
        var vendors = CodeTables.Vendors(_db.Connections);
        Assert.True(await vendors.InsertAsync(new Vendor { Code = "B", Description = "Bravo" }));
        Assert.True(await vendors.InsertAsync(new Vendor { Code = "A", Description = "Alpha" }));

        var all = await vendors.GetAllAsync();

        Assert.Equal(new[] { "Alpha", "Bravo" }, all.Select(v => v.Description));
    }

    [Fact]
    public void Failures_ReturnFallbackValuesInsteadOfThrowing()
    {
        // A database without the schema: every query fails.
        using var empty = new TempSqliteDatabase(createSchema: false);
        var vendors = CodeTables.Vendors(empty.Connections);

        Assert.Empty(vendors.GetAll());
        Assert.Null(vendors.GetById(1));
        Assert.False(vendors.Insert(new Vendor { Description = "x" }));
    }

    [Fact]
    public void Update_OnTableWithoutUpdateSupport_ReturnsFalse()
    {
        var feedSources = CodeTables.FeedSources(_db.Connections);
        Assert.False(feedSources.Update(new FeedSource { Id = 1, Description = "x" }));
    }

    /// <summary>Insert one row, read it back by description, and update it if supported.</summary>
    private static void AssertRoundTrip<T>(CodeTableRepository<T> repository, bool canUpdate) where T : class
    {
        var item = Activator.CreateInstance<T>();
        Set(item, "Code", "TEST");
        Set(item, "Description", "Test item");

        Assert.True(repository.Insert(item), $"Insert into {typeof(T).Name} failed");

        var saved = Assert.Single(repository.GetAll(), x => Get(x, "Description") as string == "Test item");

        if (!canUpdate) return;

        Set(saved, "Description", "Renamed item");
        Assert.True(repository.Update(saved), $"Update of {typeof(T).Name} failed");
        Assert.Single(repository.GetAll(), x => Get(x, "Description") as string == "Renamed item");
    }

    private static void Set(object target, string property, object value) =>
        target.GetType().GetProperty(property)?.SetValue(target, value);

    private static object? Get(object target, string property) =>
        target.GetType().GetProperty(property)?.GetValue(target);

    public void Dispose() => _db.Dispose();
}
