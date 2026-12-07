using Windows.Storage;
using Windows.Storage.FileProperties;

namespace YoEstuveAqui.Maui.Services;

/// <summary>
/// Galería en Windows: recorre la carpeta Imágenes del usuario (que incluye
/// "Camera Roll") y lee las coordenadas EXIF de cada archivo con
/// <see cref="IExifService"/>.
///
/// Se usa <see cref="System.IO"/> en lugar de <c>KnownFolders</c> porque la app
/// se empaqueta sin identidad (WindowsPackageType=None) y así no depende de
/// capacidades del paquete.
/// </summary>
public sealed class PhotoLibraryService : IPhotoLibraryService
{
    private static readonly string[] Extensiones =
    [
        ".jpg", ".jpeg", ".jpe", ".png", ".tif", ".tiff",
        ".heic", ".heif", ".webp", ".bmp", ".gif"
    ];

    private readonly IExifService _exif;

    public PhotoLibraryService(IExifService exif) => _exif = exif;

    /// <summary>En Windows no hay permiso que pedir para la carpeta del usuario.</summary>
    public Task<bool> RequestPermissionAsync(CancellationToken ct = default) => Task.FromResult(true);

    public Task<ResultadoEscaneo> ScanAsync(IProgress<int>? progreso = null, CancellationToken ct = default)
        => Task.Run(() => EscanearAsync(progreso, ct), ct);

    public async Task<byte[]?> GetBytesAsync(string identificador, CancellationToken ct = default)
    {
        try
        {
            return await File.ReadAllBytesAsync(identificador, ct);
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    public async Task<byte[]?> GetThumbnailAsync(string identificador, int lado = 320, CancellationToken ct = default)
    {
        try
        {
            // Windows ya mantiene una caché de miniaturas del Explorador.
            var archivo = await StorageFile.GetFileFromPathAsync(identificador);

            using var miniatura = await archivo.GetThumbnailAsync(
                ThumbnailMode.PicturesView,
                (uint)Math.Max(lado, 32),
                ThumbnailOptions.UseCurrentScale);

            if (miniatura is null)
                return await GetBytesAsync(identificador, ct);

            using var memoria = new MemoryStream();
            await miniatura.AsStreamForRead().CopyToAsync(memoria, ct);

            return memoria.ToArray();
        }
        catch (Exception)
        {
            // Si el shell no puede generar la miniatura, la interfaz escala la
            // foto completa.
            return await GetBytesAsync(identificador, ct);
        }
    }

    private async Task<ResultadoEscaneo> EscanearAsync(IProgress<int>? progreso, CancellationToken ct)
    {
        var fotos = new List<FotoDeGaleria>();
        var revisadas = 0;

        foreach (var ruta in EnumerarArchivos())
        {
            ct.ThrowIfCancellationRequested();

            revisadas++;
            if (revisadas % 20 == 0)
                progreso?.Report(revisadas);

            try
            {
                await using var archivo = File.OpenRead(ruta);
                var ubicacion = await _exif.ReadLocationAsync(archivo, ct);

                if (ubicacion is null)
                    continue;

                fotos.Add(new FotoDeGaleria(
                    ruta,
                    Path.GetFileName(ruta),
                    ubicacion.Latitud,
                    ubicacion.Longitud,
                    ubicacion.Fecha));
            }
            catch (IOException)
            {
                // Archivo bloqueado o en uso: se ignora.
            }
            catch (UnauthorizedAccessException)
            {
                // Sin permisos sobre ese archivo: se ignora.
            }
        }

        progreso?.Report(revisadas);
        return new ResultadoEscaneo(revisadas, fotos);
    }

    private static IEnumerable<string> EnumerarArchivos()
    {
        var opciones = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
            AttributesToSkip = System.IO.FileAttributes.System | System.IO.FileAttributes.Hidden
        };

        foreach (var carpeta in Carpetas())
        {
            if (!Directory.Exists(carpeta))
                continue;

            foreach (var ruta in Directory.EnumerateFiles(carpeta, "*", opciones))
            {
                if (Extensiones.Contains(Path.GetExtension(ruta), StringComparer.OrdinalIgnoreCase))
                    yield return ruta;
            }
        }
    }

    /// <summary>
    /// Carpeta Imágenes del usuario y, si existe, la copia de OneDrive, que es
    /// lo que la biblioteca "Imágenes" de Windows muestra cuando hay
    /// redirección a la nube.
    /// </summary>
    private static IEnumerable<string> Carpetas()
    {
        var imagenes = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        if (!string.IsNullOrEmpty(imagenes))
            yield return imagenes;

        var oneDrive = Environment.GetEnvironmentVariable("OneDrive");
        if (string.IsNullOrEmpty(oneDrive))
            yield break;

        var fotosOneDrive = Path.Combine(oneDrive, "Pictures");
        if (string.Equals(fotosOneDrive, imagenes, StringComparison.OrdinalIgnoreCase))
            yield break;

        yield return fotosOneDrive;
    }
}
