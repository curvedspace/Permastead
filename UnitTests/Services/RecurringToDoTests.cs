using System;
using System.Linq;

using Dapper;

using DataAccess.Repositories;

using Services;

using UnitTests.DataAccess;

namespace UnitTests.Services;

/// <summary>
/// Repeating TODOs: an event's next TODO is created when the current one is resolved, and the
/// startup check never adds a second open TODO for the same event.
/// </summary>
public class RecurringToDoTests : IDisposable
{
    private const long Yearly = 1, Weekly = 3, Daily = 4, Once = 5;
    private const long Unknown = 1, Abandoned = 4, Complete = 5;

    private readonly TempSqliteDatabase _db = new();
    private readonly ToDoRepository _todos;
    private readonly RecurringToDoScheduler _scheduler;

    public RecurringToDoTests()
    {
        using var connection = _db.Connections.CreateConnection();
        connection.Execute(
            "INSERT INTO Person (Id, FirstName, LastName, StartDate) VALUES (1, 'Ada', 'Grower', CURRENT_DATE);" +
            "INSERT INTO EventType (Id, Description, StartDate) VALUES (1, 'Chore', CURRENT_DATE);" +
            "INSERT INTO Frequency (Id, Code, Description, StartDate) VALUES (1, 'Y', 'Yearly', CURRENT_DATE);" +
            "INSERT INTO Frequency (Id, Code, Description, StartDate) VALUES (3, 'W', 'Weekly', CURRENT_DATE);" +
            "INSERT INTO Frequency (Id, Code, Description, StartDate) VALUES (4, 'D', 'Daily', CURRENT_DATE);" +
            "INSERT INTO Frequency (Id, Code, Description, StartDate) VALUES (5, 'O', 'Once', CURRENT_DATE);" +
            "INSERT INTO ToDoType (Id, Description, StartDate) VALUES (1, 'General', CURRENT_DATE);" +
            "INSERT INTO ToDoStatus (Id, Description, StartDate) VALUES (1, 'Unknown', CURRENT_DATE);" +
            "INSERT INTO ToDoStatus (Id, Description, StartDate) VALUES (4, 'Abandoned', CURRENT_DATE);" +
            "INSERT INTO ToDoStatus (Id, Description, StartDate) VALUES (5, 'Complete', CURRENT_DATE);");

        _todos = new ToDoRepository(_db.Connections);
        _scheduler = new RecurringToDoScheduler(_db.Connections);
    }

    [Fact]
    public void Startup_CreatesOneLinkedToDo_AndRunningAgainAddsNothing()
    {
        // weekly, last occurrence a week ago, so the next one is today
        var e = AddEvent("Clean chicken coop", Weekly, warningDays: 2, lastTrigger: DateTime.Today.AddDays(-7));

        Assert.Single(_scheduler.CreateDueToDos());
        Assert.Empty(_scheduler.CreateDueToDos());

        var todo = Assert.Single(_todos.GetAllToDos());
        Assert.Equal(e.Id, todo.EventId);
        Assert.Equal(DateTime.Today, todo.DueDate.Date); // due on the occurrence
    }

    [Fact]
    public void Resolving_CreatesTheNextOccurrence()
    {
        var e = AddEvent("Clean chicken coop", Weekly, warningDays: 2, lastTrigger: DateTime.Today.AddDays(-7));
        _scheduler.CreateDueToDos();

        Resolve(_todos.GetAllToDos().Single(), Complete);

        var next = Assert.Single(_todos.GetOpenToDosForEvent(e.Id));
        Assert.Equal(DateTime.Today.AddDays(7), next.DueDate.Date);
        Assert.Equal(DateTime.Today.AddDays(7 - 2), next.StartDate.Date); // shown from the start of the warning period
        Assert.Equal(2, _todos.GetAllToDos().Count);
    }

    [Fact]
    public void AfterResolving_StartupAndRepeatResolutions_DoNotDuplicate()
    {
        var e = AddEvent("Clean chicken coop", Weekly, warningDays: 2, lastTrigger: DateTime.Today.AddDays(-7));
        _scheduler.CreateDueToDos();
        var first = _todos.GetAllToDos().Single();
        Resolve(first, Complete);

        // the startup check sees the open TODO for the next occurrence and adds nothing
        Assert.Empty(_scheduler.CreateDueToDos());

        // saving the resolved TODO again, or resolving it a second time, must not add another
        Resolve(_todos.GetToDoFromId(first.Id), Complete);
        Assert.Null(_scheduler.OnToDoResolved(_todos.GetToDoFromId(first.Id)));

        Assert.Single(_todos.GetOpenToDosForEvent(e.Id));
        Assert.Equal(2, _todos.GetAllToDos().Count);
    }

    [Fact]
    public void AbandoningAlso_CreatesTheNextOccurrence()
    {
        var e = AddEvent("Prune orchard", Yearly, warningDays: 0, lastTrigger: DateTime.Today.AddYears(-1));
        _scheduler.CreateDueToDos();

        Resolve(_todos.GetAllToDos().Single(), Abandoned);

        var next = Assert.Single(_todos.GetOpenToDosForEvent(e.Id));
        Assert.Equal(DateTime.Today.AddYears(1), next.DueDate.Date);
    }

    [Fact]
    public void ResolvingLate_SkipsOccurrencesThatAreAlreadyPast()
    {
        var e = AddEvent("Water seedlings", Daily, warningDays: 0, lastTrigger: DateTime.Today.AddDays(-5));
        var overdue = AddToDo("Water seedlings", due: DateTime.Today.AddDays(-5), eventId: e.Id);

        Resolve(overdue, Complete);

        var next = Assert.Single(_todos.GetOpenToDosForEvent(e.Id));
        Assert.Equal(DateTime.Today.AddDays(1), next.DueDate.Date);
    }

    [Fact]
    public void Startup_LinksAnExistingUnlinkedToDo_InsteadOfAddingAnother()
    {
        var e = AddEvent("Clean chicken coop", Weekly, warningDays: 2, lastTrigger: DateTime.Today.AddDays(-7));
        var legacy = AddToDo("Clean chicken coop", due: DateTime.Today.AddDays(2), eventId: null);

        Assert.Empty(_scheduler.CreateDueToDos());

        var todo = Assert.Single(_todos.GetAllToDos());
        Assert.Equal(legacy.Id, todo.Id);
        Assert.Equal(e.Id, todo.EventId);
    }

    [Fact]
    public void OneTimeEvent_GetsExactlyOneToDo()
    {
        var e = AddEvent("Order seed potatoes", Once, warningDays: 0, lastTrigger: DateTime.Today);
        _scheduler.CreateDueToDos();

        Resolve(_todos.GetAllToDos().Single(), Complete);
        _scheduler.CreateDueToDos();

        Assert.Single(_todos.GetAllToDos());
        Assert.Empty(_todos.GetOpenToDosForEvent(e.Id));
    }

    [Fact]
    public void NoNextToDo_AfterTheEventsEndDate()
    {
        var e = AddEvent("Clean chicken coop", Weekly, warningDays: 0, lastTrigger: DateTime.Today.AddDays(-7),
            endDate: DateTime.Today.AddDays(3));
        _scheduler.CreateDueToDos();

        Resolve(_todos.GetAllToDos().Single(), Complete);

        Assert.Empty(_todos.GetOpenToDosForEvent(e.Id));
    }

    [Fact]
    public void ResolvingAHandEnteredToDo_CreatesNothing()
    {
        var todo = AddToDo("Fix the fence", due: DateTime.Today, eventId: null);

        Resolve(todo, Complete);

        Assert.Single(_todos.GetAllToDos());
    }

    private AnEvent AddEvent(string description, long frequencyId, long warningDays, DateTime lastTrigger, DateTime? endDate = null)
    {
        var e = new AnEvent
        {
            Description = description,
            ToDoTrigger = true,
            WarningDays = warningDays,
            StartDate = lastTrigger,
            EndDate = endDate ?? DateTime.MaxValue,
            LastTriggerDate = lastTrigger,
        };
        e.AnEventType.Id = 1;
        e.Assigner.Id = 1;
        e.Assignee.Id = 1;
        e.Frequency.Id = frequencyId;

        var events = new AnEventRepository(_db.Connections);
        Assert.True(events.Insert(e));
        return events.GetAll().Single(x => x.Description == description);
    }

    private ToDo AddToDo(string description, DateTime due, long? eventId)
    {
        var todo = new ToDo { Description = description, StartDate = due, DueDate = due, EventId = eventId };
        todo.ToDoType.Id = 1;
        todo.ToDoStatus.Id = Unknown;
        todo.Assigner.Id = 1;
        todo.Assignee.Id = 1;

        Assert.True(_todos.Insert(todo));
        return _todos.GetAllToDos().Single(x => x.Description == description && x.DueDate.Date == due.Date);
    }

    /// <summary>Resolves the TODO the way the app does, through ToDoService.CommitRecord.</summary>
    private void Resolve(ToDo todo, long statusId)
    {
        todo.ToDoStatus = new ToDoStatus { Id = statusId, Description = statusId == Complete ? "Complete" : "Abandoned" };
        Assert.True(ToDoService.CommitRecord(_db.Connections, todo));
    }

    public void Dispose() => _db.Dispose();
}
