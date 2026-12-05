using System.Data;

using Avalonia.Media.Imaging;

using Dapper;
using DataAccess.Infrastructure;
using Image = Models.Image;

namespace DataAccess.Repositories;

public class ImageStoreRepository
{
    private readonly IDbConnectionFactory _db;

    public ImageStoreRepository(IDbConnectionFactory db) => _db = db;

    public static Image? LoadImageFromFile(string fileName)
    {
        if (string.IsNullOrEmpty(fileName) || !File.Exists(fileName))
            return null;

        var data = File.ReadAllBytes(fileName);
        return new Image(fileName, data, data.LongLength);
    }

    public Bitmap? LoadImageFromDatabase(long id)
    {
        var sql = "SELECT i.ImageBlob FROM ImageStore i WHERE i.Id = @Id";

        using (IDbConnection connection = _db.CreateConnection())
        {
            var imageBytes = connection.ExecuteScalar<byte[]?>(sql, new { Id = id });
            if (imageBytes == null) return null;

            using var imageStream = new MemoryStream(imageBytes);
            return new Bitmap(imageStream);
        }
    }

    public Image? SaveImage(string fileName)
    {
        var image = LoadImageFromFile(fileName);
        if (image == null) return null;

        try
        {
            using (IDbConnection db = _db.CreateConnection())
            {
                string sqlQuery = "INSERT INTO ImageStore (FileName, ImageGroupId, ImageBlob, CreationDate) " +
                                  "VALUES(@FileName, 0, @ImageBlob, CURRENT_DATE);";

                if (db.Execute(sqlQuery, image) != 1) return null;

                // Dapper doesn't return the new key; the newest row for this file is the one just written.
                image.Id = db.ExecuteScalar<long>(
                    "SELECT i.Id FROM ImageStore i WHERE i.FileName = @FileName ORDER BY i.Id DESC LIMIT 1",
                    new { image.FileName });

                return image;
            }
        }
        catch (Exception e)
        {
            Serilog.Log.Error(e, "Failed to save image {FileName}", fileName);
            return null;
        }
    }
}
