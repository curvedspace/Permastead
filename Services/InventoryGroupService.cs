using DataAccess.Infrastructure;
using Models;

namespace Services;

public class InventoryGroupService
{
    public static List<InventoryGroup> GetAllInventoryGroups(ServiceMode mode)
    {
        return CodeTables.InventoryGroups(mode.Connections()).GetAll();
    }

    public static bool CommitRecord(ServiceMode mode, InventoryGroup? group)
    {
        if (group == null) return false;

        var repository = CodeTables.InventoryGroups(mode.Connections());

        // update existing records, insert new ones
        return group.Id > 0 ? repository.Update(group) : repository.Insert(group);
    }
}
