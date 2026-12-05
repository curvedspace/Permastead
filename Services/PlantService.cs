using System.Runtime.InteropServices;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using DataAccess.Repositories;
using DataAccess;

using Models;

namespace Services
{
    public class PlantService
    {
        public static List<Plant> GetAllPlants(ServiceMode mode)
        {
            return new PlantRepository(mode.Connections()).GetPlants();
        }

        public static List<TagData> GetAllTags(ServiceMode mode)
        {
            return new PlantRepository(mode.Connections()).GetAllTags();
        }
        
        public static Plant GetPlantFromId(ServiceMode mode, long id) 
        {
            return new PlantRepository(mode.Connections()).GetPlantFromId(id);
        }
        
        public static bool CommitRecord(ServiceMode serviceMode, Plant? plant)
        {
            if (plant == null) return false;

            var repository = new PlantRepository(serviceMode.Connections());

            // update existing records, insert new ones
            return plant.Id > 0 ? repository.Update(plant) : repository.Insert(plant);
        }

        public static bool DeleteRecord(ServiceMode serviceMode, Plant? plant)
        {
            if (plant == null) return false;

            // soft delete: the plant stays in the database but is no longer listed
            plant.EndDate = DateTime.Now;
            return CommitRecord(serviceMode, plant);
        }

        public static Bitmap GetPlantImage(Plant? plant)
        {
            if (plant != null)
            {
                var imageFile = AppPaths.GetPlantImageFile(plant.Id);

                if (File.Exists(imageFile))
                {
                    using var stream = File.OpenRead(imageFile);
                    return new Bitmap(stream);
                }
            }

            //use the default plant photo
            return new Bitmap(AssetLoader.Open(new Uri("avares://Permastead/Assets/plant_icon.png"), null));
        }
    }
}
