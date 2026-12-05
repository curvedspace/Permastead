using DataAccess.Infrastructure;
using Models;

namespace Services
{
    public static class VendorService
    {
        public static List<Vendor> GetAll(ServiceMode mode)
        {
            return CodeTables.Vendors(mode.Connections()).GetAll();
        }

        public static bool CommitRecord(ServiceMode mode, Vendor? vendor)
        {
            if (vendor == null) return false;

            var repository = CodeTables.Vendors(mode.Connections());

            // update existing records, insert new ones
            return vendor.Id > 0 ? repository.Update(vendor) : repository.Insert(vendor);
        }
    }
}
