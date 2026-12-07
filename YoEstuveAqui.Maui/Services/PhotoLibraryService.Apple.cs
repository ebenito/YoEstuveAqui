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

    public Task<byte[]?> GetBytesAsync(string identificador, CancellationToken ct = default)
        => Task.Run(() => LeerOriginal(identificador), ct);

    public Task<byte[]?> GetThumbnailAsync(string identificador, int lado = 320, CancellationToken ct = default)
        => Task.Run(() => CrearMiniatura(identificador, lado), ct);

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
