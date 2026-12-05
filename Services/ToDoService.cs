using DataAccess.Local;
using DataAccess;

using Models;

namespace Services
{
    public static class ToDoService
    {
        public static List<ToDo> GetAllToDos(ServiceMode mode)
        {
            var todos = new List<ToDo>();

            if (mode == ServiceMode.Local)
            {
                todos = ToDoRepository.GetAllToDos(DataConnection.GetLocalDataSource());
            }
            else
            {
                todos = DataAccess.Server.ToDoRepository.GetAllToDos(DataConnection.GetServerConnectionString());
            }

            return todos;
        }
        
        public static ToDo GetToDoById(ServiceMode mode, long id)
        {
            ToDo toDo = null;

            if (mode == ServiceMode.Local)
            {
                toDo = ToDoRepository.GetToDoFromId(DataConnection.GetLocalDataSource(),id);
            }
            else
            {
                toDo = DataAccess.Server.ToDoRepository.GetToDoFromId(DataConnection.GetServerConnectionString(),id);
            }

            return toDo;
        }
        
        public static List<ToDo> GetActiveTodos(ServiceMode mode)
        {
            var todos = new List<ToDo>();

            if (mode == ServiceMode.Local)
            {
                todos = ToDoRepository.GetActiveToDos(DataConnection.GetLocalDataSource());
            }
            else
            {
                todos = DataAccess.Server.ToDoRepository.GetActiveToDos(DataConnection.GetServerConnectionString());
            }

            return todos;
        }

        public static List<ToDo> GetUpcomingToDos(ServiceMode mode, long daysInAdvance)
        {
            var todos = new List<ToDo>();

            if (mode == ServiceMode.Local)
            {
                todos = ToDoRepository.GetUpcomingToDos(DataConnection.GetLocalDataSource(), daysInAdvance);
            }
            else
            {
                todos = DataAccess.Server.ToDoRepository.GetUpcomingToDos(DataConnection.GetServerConnectionString(), daysInAdvance);
            }

            return todos;
        }
        
        public static List<ToDoType> GetAllToDoTypes(ServiceMode mode)
        {
            return DataAccess.Infrastructure.CodeTables.ToDoTypes(mode.Connections()).GetAll();
        }

        public static List<ToDoStatus> GetAllToDoStatuses(ServiceMode mode)
        {
            return DataAccess.Infrastructure.CodeTables.ToDoStatuses(mode.Connections()).GetAll();
        }

        public static bool DoesToDoExist(ServiceMode mode, string? description)
        {
            if (mode == ServiceMode.Local)
            {
                return ToDoRepository.DoesToDoExist(description);
            }
            else
            {
                return DataAccess.Server.ToDoRepository.DoesToDoExist(description);
            }
            
        }

        public static bool CommitRecord(ServiceMode mode, ToDo? todo)
        {
            bool rtnValue = false;
        
            if (todo != null)
            {
                if (todo.Id > 0)
                {
                    if (mode == ServiceMode.Local)
                    {
                        rtnValue = ToDoRepository.Update(todo);
                    }
                    else
                    {
                        rtnValue = DataAccess.Server.ToDoRepository.Update(todo);
                    }
                }
                else
                {
                    // insert new record
                    if (mode == ServiceMode.Local)
                    {
                        rtnValue = ToDoRepository.Insert(todo);
                    }
                    else
                    {
                        rtnValue = DataAccess.Server.ToDoRepository.Insert(todo);
                    }
                }
            }

            return rtnValue;
        }

        public static bool DeleteToDo(ServiceMode mode, ToDo? todo)
        {
            bool rtnValue = false;
        
            if (todo != null)
            {
                if (todo.Id > 0)
                {
                    if (mode == ServiceMode.Local)
                    {
                        rtnValue = ToDoRepository.Delete(todo);
                    }
                    else
                    {
                        rtnValue = DataAccess.Server.ToDoRepository.Delete(todo);
                    }
                }
            }

            return rtnValue;
        }
    }
}
