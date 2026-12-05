using DataAccess.Infrastructure;
using Models;

namespace Services;

public class InventoryTypeService
{
    public static List<InventoryType> GetAllInventoryTypes(ServiceMode mode)
    {
        return CodeTables.InventoryTypes(mode.Connections()).GetAll();
    }

    public static bool CommitRecord(ServiceMode mode, InventoryType? type)
    {
        if (type == null) return false;

        var repository = CodeTables.InventoryTypes(mode.Connections());

        // update existing records, insert new ones
        return type.Id > 0 ? repository.Update(type) : repository.Insert(type);
    }
}
