namespace Models;

public class AnEvent
{
    public long Id { get; set; }

    public string? Description { get; set; }
    
    public AnEventType AnEventType { get; set; }
    
    public long AnEventTypeId { get { return this.AnEventType.Id; } }
    
    public Person Assigner { get; set; }

    public long AssignerId { get { return this.Assigner.Id; } }

    public Person Assignee { get; set; }

    public long AssigneeId { get { return this.Assignee.Id; } }
    
    public DateTime CreationDate { get; set; }

    public DateTime StartDate { get; set; }
    
    public DateTime EndDate { get; set; }
    
    public DateTime EventStartDate { get; set; }
    
    public DateTime EventEndDate { get; set; }

    public Frequency Frequency { get; set; }

    public long FrequencyId { get { return this.Frequency.Id; } }
    
    public bool ToDoTrigger { get; set; }
    
    public long WarningDays { get; set; }
    
    public DateTime LastTriggerDate { get; set; }

    public DateTime LastUpdatedDate { get; set; }

    public DateTime NextDate
    {
        get
        {
            DateTime rtnDate = DateTime.Today;

            if (LastTriggerDate == null)
            {
                switch (Frequency.Code)
                {
                    case "Y":
                        rtnDate = StartDate.Date.AddYears(1);
                        break;
                    case "M":
                        rtnDate = StartDate.Date.AddMonths(1);
                        break;
                    case "W":
                        rtnDate = StartDate.Date.AddDays(7);
                        break;
                    case "D":
                        rtnDate = StartDate.Date.AddDays(1);
                        break;
                    case "O":
                        rtnDate = StartDate.Date;
                        break;
                }
            }
            else
            {
                switch (Frequency.Code)
                {
                    case "Y":
                        rtnDate = LastTriggerDate.Date.AddYears(1);
                        break;
                    case "M":
                        rtnDate = LastTriggerDate.Date.AddMonths(1);
                        break;
                    case "W":
                        rtnDate = LastTriggerDate.Date.AddDays(7);
                        break;
                    case "D":
                        rtnDate = LastTriggerDate.Date.AddDays(1);
                        break;
                    case "O":
                        rtnDate = LastTriggerDate.Date;
                        break;
                }
            }
            
            // check for values in the past, meaning we missed the date. In this case set NextDate to now
            if (rtnDate < DateTime.Today && LastUpdatedDate < DateTime.Today && LastUpdatedDate <= DateTime.Today.AddDays(-1 * WarningDays))
                rtnDate = DateTime.Today;

            return rtnDate;
        }
    }

    /// <summary>
    /// The occurrence that follows <paramref name="occurrence"/> for this event's frequency,
    /// or null when the event does not repeat (a one-time event or an unknown frequency).
    /// </summary>
    public DateTime? NextOccurrenceAfter(DateTime occurrence)
    {
        return Frequency.Code switch
        {
            "Y" => occurrence.Date.AddYears(1),
            "M" => occurrence.Date.AddMonths(1),
            "W" => occurrence.Date.AddDays(7),
            "D" => occurrence.Date.AddDays(1),
            _ => null
        };
    }

    public long EventLength => (this.EventEndDate - this.EventStartDate).Days;

    public long DaysUntilNext => (this.NextDate - DateTime.Today).Days;
    
    public AnEvent()
    {
        this.Frequency = new Frequency();
        this.AnEventType = new AnEventType();
        this.Assigner = Person.Anonymous();
        this.Assignee = Person.Anonymous();

        this.CreationDate = DateTime.Now;
        this.StartDate = DateTime.Now.Date;
        this.EndDate = DateTime.MaxValue;
        this.LastTriggerDate = CreationDate;
        this.LastUpdatedDate = DateTime.Now;

        this.EventStartDate = DateTime.Today;
        this.EventEndDate = DateTime.Today;

        this.Description = string.Empty;
    }
}