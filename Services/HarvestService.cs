using DataAccess.Infrastructure;
using DataAccess.Repositories;
using Models;

namespace Services;

public class HarvestService
{
    public static List<Harvest> GetAllHarvests(ServiceMode mode)
    {
        return new HarvestRepository(mode.Connections()).GetAll();
    }

    public static List<HarvestType> GetAllHarvestTypes(ServiceMode mode)
    {
        return CodeTables.HarvestTypes(mode.Connections()).GetAll();
    }

    public static bool CommitRecord(ServiceMode mode, Harvest item)
    {
        var repository = new HarvestRepository(mode.Connections());

        // update existing records, insert new ones
        return item.Id > 0 ? repository.Update(item) : repository.Insert(item);
    }

    public static bool DeleteRecord(ServiceMode mode, Harvest item)
    {
        if (item.Id <= 0) return false;

        return new HarvestRepository(mode.Connections()).Delete(item);
    }
}
