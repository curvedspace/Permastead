using DataAccess.Repositories;

using Models;

namespace Services;

public class PersonService
{
    private static PersonRepository Repository(ServiceMode mode) => new(mode.Connections());

    public static List<Person> GetAllPeople(ServiceMode mode)
    {
        return Repository(mode).GetAll();
    }
    
    public static List<Person> GetAllOnsitePeople(ServiceMode mode)
    {
        return Repository(mode).GetAll(onsiteOnly: true);
    }
    
    public static List<string> GetAllCompanies(ServiceMode mode)
    {
        return Repository(mode).GetAllCompanies();
    }
    
    public static List<TagData> GetAllTags(ServiceMode mode)
    {
        return Repository(mode).GetAllTags();
    }
    
    public static Person GetPersonFromId(ServiceMode mode, long id) 
    {
        return Repository(mode).GetPersonFromId(id);
    }
    
    public static List<PersonObservation> GetObservationsForPerson(ServiceMode mode, long id)
    {
        return Repository(mode).GetAllObservationsForPerson(id);
    }
    
    public static List<PersonObservation> GetAllPersonObservations(ServiceMode mode)
    {
        return Repository(mode).GetAllPersonObservations();
    }
    
    public static bool AddPersonObservation(ServiceMode mode, PersonObservation personObs)
    {
        if (personObs == null || personObs.Person.Id <= 0) return false;

        return Repository(mode).InsertPersonObservation(personObs);
    }
    
    public static bool CommitRecord(ServiceMode mode, Person person)
    {
        if (person == null) return false;

        var repository = Repository(mode);

        // update existing records, insert new ones
        return person.Id > 0 ? repository.Update(person) : repository.Insert(person);
    }
    
    public static bool DeleteRecord(ServiceMode mode, Person? person)
    {
        if (person == null || person.Id <= 0) return false;

        return Repository(mode).Delete(person);
    }
}
