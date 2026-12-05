using DataAccess;
using DataAccess.Repositories;
using Models;

namespace Services;

public static class PlantingsService
{
    public static List<Planting> GetPlantings(ServiceMode mode)
    {
        return new PlantingsRepository(mode.Connections()).GetAllPlantings();
    }
    
    public static List<Planting> GetPlantingsByPlantedDate(ServiceMode mode)
    {
        return new PlantingsRepository(mode.Connections()).GetAllPlantings(byPlantedDate: true);
    }

    public static Planting GetPlantingFromId(ServiceMode mode, long id)
    {
        return new PlantingsRepository(mode.Connections()).GetPlantingFromId(id);
    }
    
    public static SeedPacket GetSeedPacketFromId(ServiceMode mode, long id) 
    {
        return new SeedPacketRepository(mode.Connections()).GetFromId(id);
    }
    
    public static List<GardenBed> GetGardenBeds(ServiceMode mode)
    {
        return new GardenBedRepository(mode.Connections()).GetAll();
    }

    public static bool CommitGardenBed(ServiceMode mode, GardenBed bed)
    {
        var repository = new GardenBedRepository(mode.Connections());

        // update existing records, insert new ones
        return bed.Id > 0 ? repository.Update(bed) : repository.Insert(bed);
    }
    
    public static GardenBed GetGardenBedFromId(ServiceMode mode, long id) 
    {
        return new GardenBedRepository(mode.Connections()).GetFromId(id);
    }
    
    public static List<GardenBedType> GetGardenBedTypes(ServiceMode mode)
    {
        return new GardenBedTypeRepository(mode.Connections()).GetAll();
    }
    
    public static List<PlantingState> GetPlantingStates(ServiceMode mode)
    {
        return DataAccess.Infrastructure.CodeTables.PlantingStates(mode.Connections()).GetAll();
    }
    
    public static List<StarterType> GetStarterTypes(ServiceMode mode)
    {
        return DataAccess.Infrastructure.CodeTables.StarterTypes(mode.Connections()).GetAll();
    }
    
    public static List<Seasonality> GetSeasonalities(ServiceMode mode)
    {
        return DataAccess.Infrastructure.CodeTables.Seasonalities(mode.Connections()).GetAll();
    }
    
    public static List<SeedPacket> GetSeedPackets(ServiceMode mode, bool byPlant = true)
    {
        var repository = new SeedPacketRepository(mode.Connections());

        return byPlant ? repository.GetAllByPlant() : repository.GetAllByDescription();
    }
    
    public static List<Plant> GetPlants(ServiceMode mode, bool withStartersOnly = false)
    {
        var repository = new PlantRepository(mode.Connections());

        return withStartersOnly ? repository.GetPlantsWithStarters() : repository.GetPlants();
    }

    public static List<PlantingObservation> GetObservationsForPlanting(ServiceMode mode, long id)
    {
        return new PlantingsRepository(mode.Connections()).GetAllObservationsForPlanting(id);
    }
    
    public static List<PlantingObservation> GetPlantingObservations(ServiceMode mode)
    {
        return new PlantingsRepository(mode.Connections()).GetAllPlantingObservations();
    }
    
    public static bool AddPlantingObservation(ServiceMode mode, PlantingObservation obs)
    {
        if (obs == null || obs.Planting.Id <= 0) return false;

        return new PlantingsRepository(mode.Connections()).InsertPlantingObservation(obs);
    }
    
    public static List<SeedPacketObservation> GetSeedPacketObservations(ServiceMode mode)
    {
        return new SeedPacketRepository(mode.Connections()).GetAllSeedPacketObservations();
    }
    
    public static List<SeedPacket> GetSeedPacketForPlant(ServiceMode mode, long plantId)
    {
        return new SeedPacketRepository(mode.Connections()).GetAllForPlant(plantId);
    }
    
    public static List<Planting> GetPlantingsForPlant(ServiceMode mode, long plantId)
    {
        return new PlantingsRepository(mode.Connections()).GetAllForPlant(plantId);
    }

    public static bool CommitRecord(ServiceMode mode, Planting? planting)
    {
        if (planting == null) return false;

        var repository = new PlantingsRepository(mode.Connections());

        if (planting.Id > 0) return repository.Update(planting);

        // insert new record
        var inserted = repository.Insert(planting);

        //check to see if we need to create a harvest to do
        if (inserted && planting.CreateHarvestToDo)
        {
            var harvestToDo = new ToDo();
            harvestToDo.Assignee.Id = DataConnection.GetCurrentUserId();
            harvestToDo.Description = "Harvest " + planting.Description;
            harvestToDo.DueDate = DateTime.Today.AddDays(planting.DaysToHarvest);
            harvestToDo.StartDate = harvestToDo.DueDate;
            harvestToDo.ToDoStatus.Id = 1;
            harvestToDo.ToDoType.Id = 1;

            //try to get the right to do type (gardening)
            var gardening = ToDoService.GetAllToDoTypes(mode).LastOrDefault(t => t.Description == "Gardening");
            if (gardening != null) harvestToDo.ToDoType = gardening;

            new ToDoRepository(mode.Connections()).Insert(harvestToDo);
        }

        return inserted;
    }
    
    public static bool DeleteRecord(ServiceMode mode, Planting? planting)
    {
        if (planting == null || planting.Id <= 0) return false;

        return new PlantingsRepository(mode.Connections()).Delete(planting);
    }
    
    public static List<Entity> GetPlantingsAsEntityList(ServiceMode mode)
    {
        var items = new List<Entity>();
        var plantings = GetPlantings(mode).OrderBy(x => x.Description);

        foreach (var plt in plantings)
        {
            var entity = new Entity();
            entity.Id = plt.Id;
            entity.Name = plt.Description + " (" + plt.Bed.Description + ")";
            items.Add(entity);
        }

        return items;
    }
}