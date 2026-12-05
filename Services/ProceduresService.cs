using DataAccess.Repositories;
using Models;

namespace Services;

public static class ProceduresService
{
    public static List<StandardOperatingProcedure> GetAllProcedures(ServiceMode mode)
    {
        return new ProceduresRepository(mode.Connections()).GetAll();
    }

    public static StandardOperatingProcedure GetFromId(ServiceMode mode, long Id)
    {
        return new ProceduresRepository(mode.Connections()).GetFromId(Id);
    }

    public static bool CommitRecord(ServiceMode mode, StandardOperatingProcedure currentItem)
    {
        var repository = new ProceduresRepository(mode.Connections());

        // update existing records, insert new ones
        return currentItem.Id > 0 ? repository.Update(currentItem) : repository.Insert(currentItem);
    }

    public static bool DeleteRecord(ServiceMode mode, StandardOperatingProcedure sop)
    {
        // make end date today, then update the record in the database
        sop.EndDate = DateTime.Today;

        return new ProceduresRepository(mode.Connections()).Delete(sop);
    }
}
