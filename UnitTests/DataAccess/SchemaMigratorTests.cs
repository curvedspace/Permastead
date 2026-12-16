using System;
using System.Collections.Generic;

using Dapper;

using DataAccess.Infrastructure;

namespace UnitTests.DataAccess;

public class SchemaMigratorTests : IDisposable
{
    // These tests drive the migrator themselves, so start from the unversioned baseline schema.
    private readonly TempSqliteDatabase _db = new(migrate: false);

    private static readonly SchemaMigration AddNotes =
        new(2, "Add Vendor.Notes", "ALTER TABLE Vendor ADD COLUMN Notes TEXT;");

    private static readonly SchemaMigration AddWebsite =
        new(3, "Add Vendor.Website", "ALTER TABLE Vendor ADD COLUMN Website TEXT;");

    [Fact]
    public void ExistingDatabase_WithNoVersion_IsMarkedAsBaseline()
    {
        var migrator = new SqliteSchemaMigrator(_db.Connections, Array.Empty<SchemaMigration>());

        Assert.Equal(0, migrator.GetVersion());
        Assert.Equal(1, migrator.Migrate());
        Assert.Equal(1, migrator.GetVersion());
    }

    [Fact]
    public void Migrate_AppliesPendingMigrationsInOrder_AndIsIdempotent()
    {
        // Deliberately listed out of order.
        var migrator = new SqliteSchemaMigrator(_db.Connections, new[] { AddWebsite, AddNotes });

        Assert.Equal(3, migrator.Migrate());
        Assert.Equal(3, migrator.Migrate()); // nothing left to apply; ALTERs would fail if re-run

        using var connection = _db.Connections.CreateConnection();
        connection.Execute("INSERT INTO Vendor (Code, Description, StartDate, Notes, Website) VALUES ('V', 'Vendor', CURRENT_DATE, 'n', 'w');");
    }

    [Fact]
    public void Migrate_OnlyAppliesMigrationsNewerThanTheDatabase()
    {
        new SqliteSchemaMigrator(_db.Connections, new[] { AddNotes }).Migrate();

        // Later release adds migration 3; migration 2 must not run again.
        var version = new SqliteSchemaMigrator(_db.Connections, new[] { AddNotes, AddWebsite }).Migrate();

        Assert.Equal(3, version);
    }

    [Fact]
    public void FailingMigration_IsRolledBack_AndVersionStaysAtLastSuccess()
    {
        var broken = new SchemaMigration(3, "Broken", "ALTER TABLE Vendor ADD COLUMN Good TEXT; ALTER TABLE NoSuchTable ADD COLUMN X TEXT;");
        var migrator = new SqliteSchemaMigrator(_db.Connections, new[] { AddNotes, broken });

        Assert.ThrowsAny<Exception>(() => migrator.Migrate());
        Assert.Equal(2, migrator.GetVersion());

        // The first statement of the failed migration must have been rolled back too.
        using var connection = _db.Connections.CreateConnection();
        Assert.ThrowsAny<Exception>(() => connection.Execute("SELECT Good FROM Vendor;"));
    }

    [Fact]
    public void Constructor_RejectsInvalidVersions()
    {
        Assert.Throws<ArgumentException>(() =>
            new SqliteSchemaMigrator(_db.Connections, new[] { new SchemaMigration(1, "baseline clash", "") }));
        Assert.Throws<ArgumentException>(() =>
            new SqliteSchemaMigrator(_db.Connections, new List<SchemaMigration> { AddNotes, AddNotes }));
    }

    public void Dispose() => _db.Dispose();
}
