using DataAccess.Infrastructure;
using Models;

namespace Services;

public class FrequencyService
{
    public static List<Frequency> GetAll(ServiceMode mode)
    {
        return CodeTables.Frequencies(mode.Connections()).GetAll();
    }
}
