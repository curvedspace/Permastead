using DataAccess.Repositories;
using Models;

namespace Services;

public class SeedPacketService
{
    public static bool CommitRecord(ServiceMode mode, SeedPacket? seedPacket)
    {
        if (seedPacket == null) return false;

        var repository = new SeedPacketRepository(mode.Connections());

        // update existing records, insert new ones
        return seedPacket.Id > 0 ? repository.Update(seedPacket) : repository.Insert(seedPacket);
    }
    
    public static List<SeedPacketObservation> GetObservationsForSeedPacket(ServiceMode mode, long id)
    {
        return new SeedPacketRepository(mode.Connections()).GetAllObservationsForSeedPacket(id);
    }
    
    public static bool AddObservation(ServiceMode mode, SeedPacketObservation obs)
    {
        if (obs == null || obs.SeedPacket.Id <= 0) return false;

        return new SeedPacketRepository(mode.Connections()).InsertSeedPacketObservation(obs);
    }
}
