using DataAccess.Infrastructure;
using Models;

namespace Services;

public class MeasurementsService
{
    public static List<MeasurementUnit> GetAllMeasurementTypes(ServiceMode mode)
    {
        return CodeTables.MeasurementUnits(mode.Connections()).GetAll();
    }
}
