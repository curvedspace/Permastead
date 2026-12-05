using DataAccess.Infrastructure;
using DataAccess.Repositories;
using Models;

namespace Services;

public class FoodPreservationService
{
    public static List<FoodPreservation> GetAll(ServiceMode mode)
    {
        return new PreservationRepository(mode.Connections()).GetAll();
    }
    
    public static List<FoodPreservationType> GetAllPreservationTypes(ServiceMode mode)
    {
        return CodeTables.PreservationTypes(mode.Connections()).GetAll();
    }

    public static List<PreservationStatus> GetAllPreservationStatuses(ServiceMode mode)
    {
        return CodeTables.PreservationStatuses(mode.Connections()).GetAll();
    }
    
    public static bool CommitRecord(ServiceMode mode, FoodPreservation item)
    {
        var repository = new PreservationRepository(mode.Connections());

        // update existing records, insert new ones
        return item.Id > 0 ? repository.Update(item) : repository.Insert(item);
    }
    
    public static List<FoodPreservationObservation> GetObservationsForPreservation(ServiceMode mode, long id)
    {
        return new PreservationRepository(mode.Connections()).GetAllObservationsForPreservation(id);
    }
    
    public static List<FoodPreservationObservation> GetAllPreservationObservations(ServiceMode mode)
    {
        return new PreservationRepository(mode.Connections()).GetAllPreservationObservations();
    }
    
    public static bool AddPreservationObservation(ServiceMode mode, FoodPreservationObservation obs)
    {
        if (obs == null || obs.FoodPreservation.Id <= 0) return false;

        return new PreservationRepository(mode.Connections()).InsertPreservationObservation(obs);
    }
}
