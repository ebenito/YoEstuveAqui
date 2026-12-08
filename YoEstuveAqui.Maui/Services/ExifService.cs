using MetadataExtractor;
using MetadataExtractor.Formats.Exif;

namespace YoEstuveAqui.Maui.Services;

public sealed class ExifService : IExifService
{
    public async Task<ExifLocation?> ReadLocationAsync(Stream photo, CancellationToken ct = default)
    {
        // MetadataExtractor necesita un stream con longitud conocida y posicionable,
        // así que copiamos a memoria. Las fotos de móvil no suelen ser enormes.
        using var buffer = new MemoryStream();
        await photo.CopyToAsync(buffer, ct);
        buffer.Position = 0;

        IReadOnlyList<MetadataExtractor.Directory> directories;
        try
        {
            directories = ImageMetadataReader.ReadMetadata(buffer);
        }
        catch (MetadataException)
        {
            // Algunos JPEG contienen segmentos de metadatos dañados: se ignoran.
            return null;
        }
        catch (ImageProcessingException)
        {
            // El fichero no es una imagen reconocible: se ignora.
            return null;
        }
        catch (IOException)
        {
            // El contenido está incompleto o no puede leerse: se ignora.
            return null;
        }

        var gps = directories.OfType<GpsDirectory>().FirstOrDefault();
        if (gps is null)
            return null;

        var location = gps.GetGeoLocation();
        if (location is null)
            return null;

        var geo = location.Value;
        if (geo.IsZero)
            return null;

        DateTime? fecha = null;
        var exif = directories.OfType<ExifSubIfdDirectory>().FirstOrDefault();
        var dateTime = exif?.GetDateTime(ExifDirectoryBase.TagDateTimeOriginal);
        if (dateTime.HasValue)
            fecha = dateTime.Value;

        return new ExifLocation(geo.Latitude, geo.Longitude, fecha);
    }
}
