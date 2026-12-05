using Models;

namespace DataAccess.Infrastructure
{
    /// <summary>
    /// Storage definitions for the lookup tables, and shortcuts to create their repositories.
    /// The column lists reproduce exactly what the former per-table repositories wrote.
    /// </summary>
    public static class CodeTables
    {
        private static readonly string[] CodeDates = { "Code", "Description", "StartDate", "EndDate" };
        private static readonly string[] Dates = { "Description", "StartDate", "EndDate" };
        private static readonly string[] DatesAuthor = { "Description", "StartDate", "EndDate", "AuthorId" };

        public static readonly CodeTableDefinition AnimalTypeTable = new("AnimalType", CodeDates,
            UpdateColumns: new[] { "Code", "Description", "AuthorId", "StartDate", "EndDate" });

        public static readonly CodeTableDefinition FeedSourceTable = new("FeedSource", CodeDates);

        public static readonly CodeTableDefinition FrequencyTable = new("Frequency",
            new[] { "Code", "Description", "AuthorId", "StartDate", "EndDate" });

        public static readonly CodeTableDefinition HarvestTypeTable = new("HarvestType", DatesAuthor, DatesAuthor);

        public static readonly CodeTableDefinition InventoryGroupTable = new("InventoryGroup", DatesAuthor, DatesAuthor);

        public static readonly CodeTableDefinition InventoryTypeTable = new("InventoryType", DatesAuthor, DatesAuthor);

        // Update leaves Code alone, as before.
        public static readonly CodeTableDefinition MeasurementTypeTable = new("MeasurementType",
            new[] { "Code", "Description", "StartDate", "EndDate", "AuthorId" },
            UpdateColumns: new[] { "Description", "AuthorId", "StartDate", "EndDate" });

        public static readonly CodeTableDefinition PlantingStateTable = new("PlantingState", CodeDates);

        public static readonly CodeTableDefinition PreservationStatusTable = new("PreservationStatus", Dates);

        public static readonly CodeTableDefinition PreservationTypeTable = new("PreservationType", DatesAuthor, DatesAuthor);

        public static readonly CodeTableDefinition SeasonalityTable = new("Seasonality", CodeDates);

        public static readonly CodeTableDefinition StarterTypeTable = new("StarterType", CodeDates);

        public static readonly CodeTableDefinition ToDoStatusTable = new("ToDoStatus", Dates);

        public static readonly CodeTableDefinition ToDoTypeTable = new("ToDoType", Dates);

        public static readonly CodeTableDefinition VendorTable = new("Vendor",
            new[] { "Code", "Description", "StartDate", "EndDate", "Rating" },
            UpdateColumns: new[] { "Code", "Description", "Rating", "StartDate", "EndDate" });

        public static CodeTableRepository<AnimalType> AnimalTypes(IDbConnectionFactory db) => new(db, AnimalTypeTable);
        public static CodeTableRepository<FeedSource> FeedSources(IDbConnectionFactory db) => new(db, FeedSourceTable);
        public static CodeTableRepository<Frequency> Frequencies(IDbConnectionFactory db) => new(db, FrequencyTable);
        public static CodeTableRepository<HarvestType> HarvestTypes(IDbConnectionFactory db) => new(db, HarvestTypeTable);
        public static CodeTableRepository<InventoryGroup> InventoryGroups(IDbConnectionFactory db) => new(db, InventoryGroupTable);
        public static CodeTableRepository<InventoryType> InventoryTypes(IDbConnectionFactory db) => new(db, InventoryTypeTable);
        public static CodeTableRepository<MeasurementUnit> MeasurementUnits(IDbConnectionFactory db) => new(db, MeasurementTypeTable);
        public static CodeTableRepository<PlantingState> PlantingStates(IDbConnectionFactory db) => new(db, PlantingStateTable);
        public static CodeTableRepository<PreservationStatus> PreservationStatuses(IDbConnectionFactory db) => new(db, PreservationStatusTable);
        public static CodeTableRepository<FoodPreservationType> PreservationTypes(IDbConnectionFactory db) => new(db, PreservationTypeTable);
        public static CodeTableRepository<Seasonality> Seasonalities(IDbConnectionFactory db) => new(db, SeasonalityTable);
        public static CodeTableRepository<StarterType> StarterTypes(IDbConnectionFactory db) => new(db, StarterTypeTable);
        public static CodeTableRepository<ToDoStatus> ToDoStatuses(IDbConnectionFactory db) => new(db, ToDoStatusTable);
        public static CodeTableRepository<ToDoType> ToDoTypes(IDbConnectionFactory db) => new(db, ToDoTypeTable);
        public static CodeTableRepository<Vendor> Vendors(IDbConnectionFactory db) => new(db, VendorTable);
    }
}
