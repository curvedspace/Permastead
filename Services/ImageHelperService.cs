using Avalonia.Media.Imaging;
using DataAccess.Repositories;
using Models;

namespace Services;

public class ImageHelperService
{
    /// <summary>
    /// Stores the image file in the database. Returns null if the file is missing or could not be saved.
    /// </summary>
    public static Image? SaveImage(ServiceMode mode, string fileName)
    {
        if (string.IsNullOrEmpty(fileName)) return null;

        return new ImageStoreRepository(mode.Connections()).SaveImage(fileName);
    }
    
    public static Bitmap? GetImage(ServiceMode mode, long id)
    {
        if (id <= 0) return null;

        return new ImageStoreRepository(mode.Connections()).LoadImageFromDatabase(id);
    }
}
