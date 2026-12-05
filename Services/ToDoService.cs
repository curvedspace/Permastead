using DataAccess.Infrastructure;
using DataAccess.Repositories;

using Models;

namespace Services
{
    public static class ToDoService
    {
        public static List<ToDo> GetAllToDos(ServiceMode mode)
        {
            return new ToDoRepository(mode.Connections()).GetAllToDos();
        }

        public static ToDo GetToDoById(ServiceMode mode, long id)
        {
            return new ToDoRepository(mode.Connections()).GetToDoFromId(id);
        }

        public static List<ToDo> GetActiveTodos(ServiceMode mode)
        {
            return new ToDoRepository(mode.Connections()).GetActiveToDos();
        }

        public static List<ToDo> GetUpcomingToDos(ServiceMode mode, long daysInAdvance)
        {
            return new ToDoRepository(mode.Connections()).GetUpcomingToDos(daysInAdvance);
        }

        public static List<ToDoType> GetAllToDoTypes(ServiceMode mode)
        {
            return CodeTables.ToDoTypes(mode.Connections()).GetAll();
        }

        public static List<ToDoStatus> GetAllToDoStatuses(ServiceMode mode)
        {
            return CodeTables.ToDoStatuses(mode.Connections()).GetAll();
        }

        public static bool DoesToDoExist(ServiceMode mode, string? description)
        {
            return new ToDoRepository(mode.Connections()).DoesToDoExist(description);
        }

        public static bool CommitRecord(ServiceMode mode, ToDo? todo)
        {
            if (todo == null) return false;

            var repository = new ToDoRepository(mode.Connections());

            // update existing records, insert new ones
            return todo.Id > 0 ? repository.Update(todo) : repository.Insert(todo);
        }

        public static bool DeleteToDo(ServiceMode mode, ToDo? todo)
        {
            if (todo == null || todo.Id <= 0) return false;

            return new ToDoRepository(mode.Connections()).Delete(todo);
        }
    }
}
