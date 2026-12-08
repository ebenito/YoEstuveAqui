#if IOS || MACCATALYST
using CoreGraphics;
using Foundation;
using Photos;
using UIKit;

namespace YoEstuveAqui.Maui.Services;

/// <summary>
/// Galería en iOS y Mac Catalyst. Usa el framework <c>Photos</c>: cada
/// <c>PHAsset</c> ya expone la ubicación y la fecha, así que no hay que leer el
/// EXIF de cada archivo.
/// </summary>
public sealed class PhotoLibraryService : IPhotoLibraryService
{
    private readonly IExifService _exif;

    public PhotoLibraryService(IExifService exif) => _exif = exif;

    public async Task<bool> RequestPermissionAsync(CancellationToken ct = default)
    {
        var estado = PHPhotoLibrary.GetAuthorizationStatus(PHAccessLevel.ReadWrite);

        if (estado is not (PHAuthorizationStatus.Authorized or PHAuthorizationStatus.Limited))
            estado = await PHPhotoLibrary.RequestAuthorizationAsync(PHAccessLevel.ReadWrite);

        // "Limited" (iOS 14+) permite trabajar con las fotos que el usuario
        // haya autorizado, así que lo tratamos como acceso concedido.
        return estado is PHAuthorizationStatus.Authorized or PHAuthorizationStatus.Limited;
    }

    public Task<ResultadoEscaneo> ScanAsync(IProgress<int>? progreso = null, CancellationToken ct = default)
        => Task.Run(() => Escanear(progreso, ct), ct);

    public Task<ResultadoEscaneo> ScanFolderAsync(
        string rutaCarpeta,
        IProgress<int>? progreso = null,
        CancellationToken ct = default)
        => Task.Run(() => EscanearCarpetaAsync(rutaCarpeta, progreso, ct), ct);

    /// <summary>
    /// El selector de documentos del sistema ya concede acceso a la carpeta
    /// elegida; no hace falta pedir permiso de la fototeca.
    /// </summary>
    public Task<bool> RequestFolderAccessAsync(CancellationToken ct = default) => Task.FromResult(true);

    public Task<byte[]?> GetBytesAsync(string identificador, CancellationToken ct = default)
        => Task.Run(
            () => File.Exists(identificador)
                ? LeerArchivoLocal(identificador)
                : LeerOriginal(identificador),
            ct);

    public Task<byte[]?> GetThumbnailAsync(string identificador, int lado = 320, CancellationToken ct = default)
        => Task.Run(
            () => File.Exists(identificador)
                ? CrearMiniaturaDeArchivo(identificador, lado)
                : CrearMiniatura(identificador, lado),
            ct);

    private static ResultadoEscaneo Escanear(IProgress<int>? progreso, CancellationToken ct)
    {
        var opciones = new PHFetchOptions
        {
            SortDescriptors = [new NSSortDescriptor("creationDate", false)]
        };

        using var assets = PHAsset.FetchAssets(PHAssetMediaType.Image, opciones);

        var fotos = new List<FotoDeGaleria>();
        var revisadas = 0;

        for (nint i = 0; i < assets.Count; i++)
        {
            ct.ThrowIfCancellationRequested();

            revisadas++;
            if (revisadas % 50 == 0)
                progreso?.Report(revisadas);

            var asset = assets[i] as PHAsset;
            if (asset is null)
                continue;

            var ubicacion = asset.Location;
            if (ubicacion is null)
                continue;

            var coordenada = ubicacion.Coordinate;
            if (coordenada.Latitude == 0 && coordenada.Longitude == 0)
                continue;

#pragma warning disable CA1422 // OriginalFilename vale en iOS 15-26; Filename solo existe desde iOS 27.
            var nombre = PHAssetResource.GetAssetResources(asset)
                .FirstOrDefault()?.OriginalFilename
                ?? asset.LocalIdentifier;
#pragma warning restore CA1422

            DateTime? fecha = asset.CreationDate is { } creacion ? (DateTime)creacion : null;

            fotos.Add(new FotoDeGaleria(
                asset.LocalIdentifier,
                nombre,
                coordenada.Latitude,
                coordenada.Longitude,
                fecha));
        }

        progreso?.Report(revisadas);
        return new ResultadoEscaneo(revisadas, fotos);
    }

    private async Task<ResultadoEscaneo> EscanearCarpetaAsync(
        string rutaCarpeta,
        IProgress<int>? progreso,
        CancellationToken ct)
    {
        var fotos = new List<FotoDeGaleria>();
        var revisadas = 0;

        foreach (var ruta in ArchivosDeFoto.Enumerar(rutaCarpeta))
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

    private static byte[]? LeerArchivoLocal(string ruta)
    {
        try
        {
            return File.ReadAllBytes(ruta);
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

    private static byte[]? CrearMiniaturaDeArchivo(string ruta, int lado)
    {
        try
        {
            using var imagen = UIImage.FromFile(ruta);
            if (imagen is null || imagen.Size.Width <= 0 || imagen.Size.Height <= 0)
                return null;

            var escala = Math.Min(
                (nfloat)lado / imagen.Size.Width,
                (nfloat)lado / imagen.Size.Height);

            var tamano = new CGSize(imagen.Size.Width * escala, imagen.Size.Height * escala);

            // UIGraphicsImageRenderer dibuja la imagen ya orientada y escala en
            // una sola pasada; UIImage.Scale dejó de admitirse en iOS 17.
            using var lienzo = new UIGraphicsImageRenderer(tamano);
            using var miniatura = lienzo.CreateImage(
                _ => imagen.Draw(new CGRect(CGPoint.Empty, tamano)));

            using var datos = miniatura.AsJPEG(0.8f);

            return datos?.ToArray();
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static PHAsset? Buscar(string identificador)
    {
        using var resultado = PHAsset.FetchAssetsUsingLocalIdentifiers([identificador], null);
        return resultado.FirstOrDefault() as PHAsset;
    }

    private static byte[]? LeerOriginal(string identificador)
    {
        using var asset = Buscar(identificador);
        if (asset is null)
            return null;

        var tarea = new TaskCompletionSource<byte[]?>();

        var opciones = new PHImageRequestOptions
        {
            NetworkAccessAllowed = true,
            DeliveryMode = PHImageRequestOptionsDeliveryMode.HighQualityFormat,
            ResizeMode = PHImageRequestOptionsResizeMode.None
        };

        // RequestImageDataAndOrientation devuelve el archivo tal cual está en la
        // fototeca (JPEG, HEIC...), sin recomprimir.
        PHImageManager.DefaultManager.RequestImageDataAndOrientation(
            asset,
            opciones,
            (datos, uti, orientacion, informacion) => tarea.TrySetResult(datos?.ToArray()));

        return tarea.Task.GetAwaiter().GetResult();
    }

    private static byte[]? CrearMiniatura(string identificador, int lado)
    {
        using var asset = Buscar(identificador);
        if (asset is null)
            return null;

        var tarea = new TaskCompletionSource<byte[]?>();

        var opciones = new PHImageRequestOptions
        {
            NetworkAccessAllowed = true,
            DeliveryMode = PHImageRequestOptionsDeliveryMode.HighQualityFormat,
            ResizeMode = PHImageRequestOptionsResizeMode.Fast
        };

        PHImageManager.DefaultManager.RequestImageForAsset(
            asset,
            new CGSize(lado, lado),
            PHImageContentMode.AspectFill,
            opciones,
            (imagen, informacion) =>
            {
                if (imagen is null)
                {
                    tarea.TrySetResult(null);
                    return;
                }

                using var datos = imagen.AsJPEG(0.8f);
                tarea.TrySetResult(datos?.ToArray());
            });

        return tarea.Task.GetAwaiter().GetResult();
    }
}
#endif
