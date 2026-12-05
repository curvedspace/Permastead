using Models;

namespace Services;

public class FinderService
{
    public static List<SearchResult> FindRecords(ServiceMode mode,  string searchText)
    {
        var items = new List<SearchResult>();

        
        if (!string.IsNullOrWhiteSpace(searchText))
        {
            // start with observations
            items = new DataAccess.Repositories.ObservationRepository(mode.Connections()).GetSearchResults(searchText);
            
            //search ToDos
            items.AddRange(new DataAccess.Repositories.ToDoRepository(mode.Connections()).GetSearchResults(searchText));
            
            //now plants
            items.AddRange(new DataAccess.Repositories.PlantRepository(mode.Connections()).GetSearchResults(searchText));
            
            //now inventory
            items.AddRange(new DataAccess.Repositories.InventoryRepository(mode.Connections()).GetSearchResults(searchText));
            
            //now procedures
            items.AddRange(new DataAccess.Repositories.ProceduresRepository(mode.Connections()).GetSearchResults(searchText));
            
            //now events
            items.AddRange(new DataAccess.Repositories.AnEventRepository(mode.Connections()).GetSearchResults(searchText));
            
            //now people
            items.AddRange(new DataAccess.Repositories.PersonRepository(mode.Connections()).GetSearchResults(searchText));
        }
        
        
        return items;
    }
}