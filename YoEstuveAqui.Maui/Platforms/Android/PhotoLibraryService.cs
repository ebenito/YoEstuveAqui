using Android.Content;
using Android.Graphics;
using Android.Media;
using Android.Provider;
using Microsoft.Maui.ApplicationModel;

namespace YoEstuveAqui.Maui.Services;

/// <summary>
/// Galería en Android. Lee la tabla de imágenes de <c>MediaStore</c>, que
/// normalmente ya trae latitud y longitud, y recurre al EXIF del archivo cuando
/// esas columnas vienen vacías (Android 10+ las marcó como obsoletas).
/// </summary>
public sealed class PhotoLibraryService : IPhotoLibraryService
{
    // Nombres de columna de MediaStore. Las constantes de InterfaceConsts están
    // obsoletas desde API 29, pero las columnas siguen existiendo y siguen
    // rellenándose al indexar la galería.
    private const string ColumnaLatitud = "latitude";
    private const string ColumnaLongitud = "longitude";

    private readonly IExifService _exif;

    public PhotoLibraryService(IExifService exif) => _exif = exif;

    public async Task<bool> RequestPermissionAsync(CancellationToken ct = default)
    {
        // En Android 13+ es READ_MEDIA_IMAGES; en versiones anteriores,
        // READ_EXTERNAL_STORAGE. MAUI resuelve el permiso correcto.
        var estado = await Permissions.CheckStatusAsync<Permissions.Photos>();

        if (estado != PermissionStatus.Granted)
            estado = await Permissions.RequestAsync<Permissions.Photos>();

        return estado == PermissionStatus.Granted;
    }

    public Task<ResultadoEscaneo> ScanAsync(IProgress<int>? progreso = null, CancellationToken ct = default)
        => Task.Run(() => Escanear(progreso, ct), ct);

    public Task<ResultadoEscaneo> ScanFolderAsync(
        string rutaCarpeta,
        IProgress<int>? progreso = null,
        CancellationToken ct = default)
        => Task.Run(() => EscanearCarpetaAsync(rutaCarpeta, progreso, ct), ct);

    /// <summary>
    /// Leer los archivos de una carpeta elegida con el selector del sistema
    /// requiere el permiso de imágenes en Android.
    /// </summary>
    public Task<bool> RequestFolderAccessAsync(CancellationToken ct = default)
        => RequestPermissionAsync(ct);

    public Task<byte[]?> GetBytesAsync(string identificador, CancellationToken ct = default)
        => Task.Run(() => LeerArchivo(identificador, ct), ct);

    public Task<byte[]?> GetThumbnailAsync(string identificador, int lado = 320, CancellationToken ct = default)
        => Task.Run(() => CrearMiniatura(identificador, lado), ct);

    private static ResultadoEscaneo Escanear(IProgress<int>? progreso, CancellationToken ct)
    {
        var resolver = Android.App.Application.Context.ContentResolver;
        var coleccion = MediaStore.Images.Media.ExternalContentUri;

        var fotos = new List<FotoDeGaleria>();
        var revisadas = 0;

        if (resolver is null || coleccion is null)
            return new ResultadoEscaneo(0, fotos);

        string[] columnas =
        [
            MediaStore.Images.Media.InterfaceConsts.Id,
            MediaStore.Images.Media.InterfaceConsts.DisplayName,
            ColumnaLatitud,
            ColumnaLongitud,
            MediaStore.Images.Media.InterfaceConsts.DateTaken,
            MediaStore.Images.Media.InterfaceConsts.DateAdded
        ];

        using var cursor = resolver.Query(
            coleccion,
            columnas,
            null,
            null,
            $"{MediaStore.Images.Media.InterfaceConsts.DateAdded} DESC");

        if (cursor is null)
            return new ResultadoEscaneo(0, fotos);

        var cId = cursor.GetColumnIndexOrThrow(MediaStore.Images.Media.InterfaceConsts.Id);
        var cNombre = cursor.GetColumnIndexOrThrow(MediaStore.Images.Media.InterfaceConsts.DisplayName);
        var cLatitud = cursor.GetColumnIndexOrThrow(ColumnaLatitud);
        var cLongitud = cursor.GetColumnIndexOrThrow(ColumnaLongitud);
        var cFechaTomada = cursor.GetColumnIndexOrThrow(MediaStore.Images.Media.InterfaceConsts.DateTaken);
        var cFechaAgregada = cursor.GetColumnIndexOrThrow(MediaStore.Images.Media.InterfaceConsts.DateAdded);

        while (cursor.MoveToNext())
        {
            ct.ThrowIfCancellationRequested();

            revisadas++;
            if (revisadas % 50 == 0)
                progreso?.Report(revisadas);

            var id = cursor.GetLong(cId);
            var uri = ContentUris.WithAppendedId(coleccion, id);
            if (uri is null)
                continue;

            var latitud = 0d;
            var longitud = 0d;
            var tieneCoordenadas = false;

            if (!cursor.IsNull(cLatitud) && !cursor.IsNull(cLongitud))
            {
                latitud = cursor.GetDouble(cLatitud);
                longitud = cursor.GetDouble(cLongitud);
                tieneCoordenadas = latitud != 0 || longitud != 0;
            }

            if (!tieneCoordenadas)
            {
                // (0, 0) es lo que devuelve MediaStore cuando la foto no tiene
                // GPS; en ese caso se intenta leer el EXIF del propio archivo.
                var exif = LeerUbicacionExif(resolver, uri);
                if (exif is null)
                    continue;

                latitud = exif.Value.Latitud;
                longitud = exif.Value.Longitud;
            }

            var nombre = cursor.GetString(cNombre) ?? $"foto-{id}.jpg";

            DateTime? fecha = null;
            var columnaFecha = cursor.IsNull(cFechaTomada) ? cFechaAgregada : cFechaTomada;
            if (!cursor.IsNull(columnaFecha))
                fecha = DateTimeOffset.FromUnixTimeMilliseconds(cursor.GetLong(columnaFecha)).LocalDateTime;

            fotos.Add(new FotoDeGaleria(uri.ToString()!, nombre, latitud, longitud, fecha));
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
                    System.IO.Path.GetFileName(ruta),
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

    private static (double Latitud, double Longitud)? LeerUbicacionExif(
        ContentResolver resolver,
        Android.Net.Uri uri)
    {
        try
        {
            using var flujo = resolver.OpenInputStream(uri);
            if (flujo is null)
                return null;

            using var exif = new ExifInterface(flujo);
            var punto = new float[2];

            if (!exif.GetLatLong(punto))
                return null;

            if (punto[0] == 0 && punto[1] == 0)
                return null;

            return (punto[0], punto[1]);
        }
        catch (IOException)
        {
            return null;
        }
    }

    private static byte[]? LeerArchivo(string identificador, CancellationToken ct)
    {
        using var origen = AbrirFlujo(identificador);
        if (origen is null)
            return null;

        using var memoria = new MemoryStream();
        origen.CopyTo(memoria);
        ct.ThrowIfCancellationRequested();

        return memoria.ToArray();
    }

    /// <summary>
    /// Abre una foto de la galería (URI <c>content://</c>) o de una carpeta
    /// elegida por el usuario (ruta de archivo normal).
    /// </summary>
    private static System.IO.Stream? AbrirFlujo(string identificador)
    {
        if (File.Exists(identificador))
            return File.OpenRead(identificador);

        var uri = Android.Net.Uri.Parse(identificador);
        if (uri is null)
            return null;

        return Android.App.Application.Context.ContentResolver?.OpenInputStream(uri);
    }

    private static byte[]? CrearMiniatura(string identificador, int lado)
    {
        // Primera pasada: solo medir, sin decodificar los píxeles.
        var medidas = new BitmapFactory.Options { InJustDecodeBounds = true };
        using (var flujo = AbrirFlujo(identificador))
        {
            if (flujo is null)
                return null;

            BitmapFactory.DecodeStream(flujo, null, medidas);
        }

        if (medidas.OutWidth <= 0 || medidas.OutHeight <= 0)
            return null;

        var opciones = new BitmapFactory.Options
        {
            InSampleSize = CalcularMuestra(medidas.OutWidth, medidas.OutHeight, lado)
        };

        using var origen = AbrirFlujo(identificador);
        if (origen is null)
            return null;

        using var decodificada = BitmapFactory.DecodeStream(origen, null, opciones);
        if (decodificada is null)
            return null;

        var grados = LeerOrientacion(identificador);
        Bitmap final = decodificada;

        if (grados != 0)
        {
            using var matriz = new Matrix();
            matriz.PostRotate(grados);

            final = Bitmap.CreateBitmap(
                decodificada, 0, 0, decodificada.Width, decodificada.Height, matriz, true)
                ?? decodificada;
        }

        try
        {
            using var salida = new MemoryStream();
            final.Compress(Bitmap.CompressFormat.Jpeg!, 80, salida);
            return salida.ToArray();
        }
        finally
        {
            if (!ReferenceEquals(final, decodificada))
                final.Recycle();
        }
    }

    private static int CalcularMuestra(int ancho, int alto, int lado)
    {
        var muestra = 1;

        while (ancho / (muestra * 2) >= lado && alto / (muestra * 2) >= lado)
            muestra *= 2;

        return muestra;
    }

    /// <summary>
    /// Las fotos de cámara suelen venir guardadas en horizontal con la
    /// orientación en el EXIF; sin esto, la rejilla las mostraría giradas.
    /// </summary>
    private static int LeerOrientacion(string identificador)
    {
        try
        {
            using var flujo = AbrirFlujo(identificador);
            if (flujo is null)
                return 0;

            using var exif = new ExifInterface(flujo);
            var orientacion = exif.GetAttributeInt(ExifInterface.TagOrientation, (int)Orientation.Normal);

            return (Orientation)orientacion switch
            {
                Orientation.Rotate90 => 90,
                Orientation.Rotate180 => 180,
                Orientation.Rotate270 => 270,
                _ => 0
            };
        }
        catch (IOException)
        {
            return 0;
        }
    }
}
