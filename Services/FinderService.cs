using DataAccess;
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
            if (mode == ServiceMode.Local)
            {
                items = DataAccess.Local.ObservationRepository.GetSearchResults(DataConnection.GetLocalDataSource(),  searchText);
            }
            else
            {
                items = DataAccess.Server.ObservationRepository.GetSearchResults(DataConnection.GetServerConnectionString(),  searchText);
            }
            
            //search ToDos
            items.AddRange(new DataAccess.Repositories.ToDoRepository(mode.Connections()).GetSearchResults(searchText));
            
            //now plants
            if (mode == ServiceMode.Local)
            {
                items.AddRange(DataAccess.Local.PlantRepository.GetSearchResults(DataConnection.GetLocalDataSource(),  searchText));
            }
            else
            {
                items.AddRange(DataAccess.Server.PlantRepository.GetSearchResults(DataConnection.GetServerConnectionString(),  searchText));
            }
            
            //now inventory
            if (mode == ServiceMode.Local)
            {
                items.AddRange(DataAccess.Local.InventoryRepository.GetSearchResults(DataConnection.GetLocalDataSource(),  searchText));
            }
            else
            {
                items.AddRange(DataAccess.Server.InventoryRepository.GetSearchResults(DataConnection.GetServerConnectionString(),  searchText));
            }
            
            //now procedures
            items.AddRange(new DataAccess.Repositories.ProceduresRepository(mode.Connections()).GetSearchResults(searchText));
            
            //now events
            items.AddRange(new DataAccess.Repositories.AnEventRepository(mode.Connections()).GetSearchResults(searchText));
            
            //now people
            if (mode == ServiceMode.Local)
            {
                items.AddRange(DataAccess.Local.PersonRepository.GetSearchResults(DataConnection.GetLocalDataSource(),  searchText));
            }
            else
            {
                items.AddRange(DataAccess.Server.PersonRepository.GetSearchResults(DataConnection.GetServerConnectionString(),  searchText));
            }
        }
        
        
        return items;
    }
}