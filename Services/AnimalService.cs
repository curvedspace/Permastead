using DataAccess.Infrastructure;
using DataAccess.Repositories;
using Models;

namespace Services;

public static class AnimalService
{
    private static AnimalRepository Repository(ServiceMode mode) => new(mode.Connections());

    public static List<Animal> GetAllAnimals(ServiceMode mode)
    {
        return Repository(mode).GetAll();
    }
    
    public static List<AnimalType> GetAllAnimalTypes(ServiceMode mode)
    {
        return CodeTables.AnimalTypes(mode.Connections()).GetAll();
    }
    
    public static List<TagData> GetAllTags(ServiceMode mode)
    {
        return Repository(mode).GetAllTags();
    }
    
    public static List<AnimalObservation> GetObservationsForAnimal(ServiceMode mode, long id)
    {
        return Repository(mode).GetAllObservationsForAnimal(id);
    }
    
    public static List<AnimalObservation> GetAnimalObservations(ServiceMode mode)
    {
        return Repository(mode).GetAllAnimalObservations();
    }
    
    public static bool AddAnimalObservation(ServiceMode mode, AnimalObservation obs)
    {
        if (obs == null || obs.Animal.Id <= 0) return false;

        return Repository(mode).InsertAnimalObservation(obs);
    }
    
    public static List<Entity> GetAnimalsAsEntityList(ServiceMode mode)
    {
        return GetAllAnimals(mode).Select(animal => new Entity { Id = animal.Id, Name = animal.Name }).ToList();
    }
    
    public static bool CommitRecord(ServiceMode mode, Animal item)
    {
        var repository = Repository(mode);

        // update existing records, insert new ones
        return item.Id > 0 ? repository.Update(item) : repository.Insert(item);
    }
    
    public static bool CommitAnimalTypeRecord(ServiceMode mode, AnimalType item)
    {
        var repository = CodeTables.AnimalTypes(mode.Connections());

        // update existing records, insert new ones
        return item.Id > 0 ? repository.Update(item) : repository.Insert(item);
    }
}
