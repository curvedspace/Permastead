using DataAccess.Repositories;
using Models;

namespace Services;

public class EventsService
{
    public static List<AnEvent> GetAllEvents(ServiceMode mode)
    {
        return new AnEventRepository(mode.Connections()).GetAll();
    }

    public static List<AnEventType> GetAllEventTypes(ServiceMode mode)
    {
        return new AnEventTypeRepository(mode.Connections()).GetAll();
    }

    public static bool CommitRecord(ServiceMode mode, AnEvent currentItem)
    {
        var repository = new AnEventRepository(mode.Connections());

        // update existing records, insert new ones
        return currentItem.Id > 0 ? repository.Update(currentItem) : repository.Insert(currentItem);
    }
    
    public static List<AnEvent> GetNextBirthdays(ServiceMode mode)
    {
        var myEvents = GetAllEvents(mode);
        
        myEvents = myEvents.Where(x=> (x.AnEventType.Description == "Birthday" || x.AnEventType.Description == "Anniversary")).OrderBy(x => x.DaysUntilNext).ToList();

        return myEvents;
    }
    
    public static List<AnEvent> GetNextHolidays(ServiceMode mode)
    {
        var myEvents = GetAllEvents(mode);
        
        myEvents = myEvents.Where(x=>x.AnEventType.Description == "Holiday").OrderBy(x => x.DaysUntilNext).ToList();

        return myEvents;
    }
    
    public static List<AnEvent> GetNextPlaceEvents(ServiceMode mode)
    {
        var myEvents = GetAllEvents(mode);
        
        myEvents = myEvents.Where(x=>x.AnEventType.Description == "Phenology").OrderBy(x => x.DaysUntilNext).ToList();

        return myEvents;
    }
    
    public static List<AnEvent> GetCurrentHoliday(ServiceMode mode)
    {
        var myEvents = GetAllEvents(mode);
        var myReturn = new List<AnEvent>();
        
        myEvents = myEvents.Where(x=>x.AnEventType.Description == "Holiday").ToList();

        foreach (var x in myEvents)
        {
            var startDt = new DateTime(DateTime.Today.Year, x.EventStartDate.Month, x.EventStartDate.Day);
            var endDt = new DateTime(DateTime.Today.Year, x.EventEndDate.Month, x.EventEndDate.Day);
            
            // go back to last year if the end date crosses over a year end
            if (x.EventStartDate.Year != x.EventEndDate.Year) startDt = startDt.AddYears(-1);
            
            // if end date is less than start date, assume it crosses a yearend 
            if (startDt > endDt) endDt = endDt.AddYears(1);

            if ((startDt <= DateTime.Today && endDt >= DateTime.Today) || startDt == DateTime.Today)
            {
                myReturn.Add(x);
            }
        }

        return myReturn;
    }
    
    public static bool DeleteEvent(ServiceMode mode, AnEvent currentItem)
    {
        if (currentItem == null || currentItem.Id <= 0) return false;

        return new AnEventRepository(mode.Connections()).Delete(currentItem);
    }
}