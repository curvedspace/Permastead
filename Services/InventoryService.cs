using DataAccess.Repositories;
using Models;

namespace Services;

public static class InventoryService
{
    private static InventoryRepository Repository(ServiceMode mode) => new(mode.Connections());

    public static List<Inventory> GetAllInventory(ServiceMode mode)
    {
        return Repository(mode).GetAll();
    }
    
    public static Inventory GetInventoryFromId(ServiceMode mode, long id)
    {
        return Repository(mode).GetInventoryFromId(id);
    }
    
    public static List<string> GetAllBrands(ServiceMode mode)
    {
        return Repository(mode).GetAllBrands();
    }
    
    public static List<string> GetAllRooms(ServiceMode mode)
    {
        return Repository(mode).GetAllRooms();
    }
    
    /// <summary>
    /// Groups used on inventory items, supplemented with the reference table, sorted.
    /// </summary>
    public static List<string> GetAllGroups(ServiceMode mode)
    {
        var defaults = InventoryGroupService.GetAllInventoryGroups(mode).Select(g => g.Description);

        return MergeSorted(Repository(mode).GetAllGroups(), defaults);
    }
    
    /// <summary>
    /// Types used on inventory items, supplemented with the reference table, sorted.
    /// </summary>
    public static List<string> GetAllTypes(ServiceMode mode)
    {
        var defaults = InventoryTypeService.GetAllInventoryTypes(mode).Select(t => t.Description);

        return MergeSorted(Repository(mode).GetAllTypes(), defaults);
    }

    private static List<string> MergeSorted(List<string> list, IEnumerable<string?> defaults)
    {
        foreach (var item in defaults)
        {
            if (item != null && !list.Contains(item)) list.Add(item);
        }

        list.Sort();
        return list;
    }
    
    public static List<TagData> GetAllTags(ServiceMode mode)
    {
        return Repository(mode).GetAllTags();
    }
    
    public static bool CommitRecord(ServiceMode mode, Inventory inventory)
    {
        if (inventory == null) return false;

        var repository = Repository(mode);

        // update existing records, insert new ones
        return inventory.Id > 0 ? repository.Update(inventory) : repository.Insert(inventory);
    }
    
    public static bool DeleteRecord(ServiceMode mode, Inventory? inventory)
    {
        if (inventory == null || inventory.Id <= 0) return false;

        return Repository(mode).Delete(inventory);
    }
    
    public static List<InventoryObservation> GetObservationsForInventoryItem(ServiceMode mode, long id)
    {
        return Repository(mode).GetAllObservationsForInventoryItem(id);
    }
    
    public static List<InventoryObservation> GetAllInventoryObservations(ServiceMode mode)
    {
        return Repository(mode).GetAllInventoryObservations();
    }
    
    public static bool AddInventoryObservation(ServiceMode mode, InventoryObservation obs)
    {
        if (obs == null || obs.Inventory.Id <= 0) return false;

        return Repository(mode).InsertInventoryObservation(obs);
    }
}
