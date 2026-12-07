namespace YoEstuveAqui.Maui.Services;

/// <summary>Ubicación y fecha extraídas de los metadatos EXIF de una foto.</summary>
public sealed record ExifLocation(double Latitud, double Longitud, DateTime? Fecha);

/// <summary>
/// Lectura de metadatos EXIF. Sustituye a la librería <c>ExifLib</c> del proyecto WP7
/// por <c>MetadataExtractor</c>, que es multiplataforma y se mantiene activamente.
/// </summary>
public interface IExifService
{
    Task<ExifLocation?> ReadLocationAsync(Stream photo, CancellationToken ct = default);
}
