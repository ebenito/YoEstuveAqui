namespace YoEstuveAqui.Maui.Services;

/// <summary>
/// Foto encontrada en la galería del dispositivo que tiene coordenadas GPS.
/// </summary>
/// <param name="Identificador">
/// Clave estable dentro de la plataforma: ruta completa en Windows, URI
/// <c>content://</c> en Android o <c>localIdentifier</c> en iOS/Mac Catalyst.
/// Es lo que se guarda en la base de datos para poder volver a abrir la foto
/// en cualquier arranque posterior.
/// </param>
/// <param name="Nombre">Nombre visible del archivo original.</param>
public sealed record FotoDeGaleria(
    string Identificador,
    string Nombre,
    double Latitud,
    double Longitud,
    DateTime? Fecha);

/// <summary>Resultado de recorrer la galería del dispositivo.</summary>
/// <param name="Revisadas">Número de fotos examinadas, con o sin GPS.</param>
/// <param name="Fotos">Solo las que llevan coordenadas.</param>
public sealed record ResultadoEscaneo(int Revisadas, IReadOnlyList<FotoDeGaleria> Fotos);

/// <summary>
/// Acceso a la galería de fotos del dispositivo.
///
/// Cada plataforma implementa esta interfaz con su propia API:
///   - Android: <c>MediaStore.Images.Media</c> (permiso <c>READ_MEDIA_IMAGES</c>).
///   - iOS/Mac Catalyst: <c>Photos</c> (<c>PHAsset</c>).
///   - Windows: carpeta Imágenes del usuario, leyendo el EXIF de cada archivo.
///
/// Ninguna implementación copia las fotos: solo guarda un identificador y lee
/// los bytes cuando la interfaz los necesita.
/// </summary>
public interface IPhotoLibraryService
{
    /// <summary>
    /// Pide permiso para leer la galería. Devuelve <c>false</c> si el usuario lo
    /// deniega; en ese caso conviene avisar y no seguir escaneando.
    /// </summary>
    Task<bool> RequestPermissionAsync(CancellationToken ct = default);

    /// <summary>
    /// Recorre la galería completa y devuelve las fotos con coordenadas GPS.
    /// Puede tardar: se ejecuta en segundo plano.
    /// </summary>
    /// <param name="progreso">Número de fotos revisadas hasta el momento.</param>
    Task<ResultadoEscaneo> ScanAsync(IProgress<int>? progreso = null, CancellationToken ct = default);

    /// <summary>
    /// Recorre una carpeta concreta (y sus subcarpetas) en lugar de la galería
    /// del dispositivo. El usuario la elige con el selector de carpetas.
    /// </summary>
    /// <param name="rutaCarpeta">Ruta de la carpeta seleccionada.</param>
    /// <param name="progreso">Número de fotos revisadas hasta el momento.</param>
    Task<ResultadoEscaneo> ScanFolderAsync(
        string rutaCarpeta,
        IProgress<int>? progreso = null,
        CancellationToken ct = default);

    /// <summary>
    /// Comprueba o pide el acceso necesario para leer una carpeta elegida por el
    /// usuario. En Windows y Apple no hace falta nada; en Android se necesita el
    /// permiso de lectura de imágenes.
    /// </summary>
    Task<bool> RequestFolderAccessAsync(CancellationToken ct = default);

    /// <summary>Bytes de la foto original (para la pantalla de detalle).</summary>
    Task<byte[]?> GetBytesAsync(string identificador, CancellationToken ct = default);

    /// <summary>
    /// Miniatura JPEG del lado indicado (para la rejilla). Evita cargar fotos
    /// completas de varios megas en la lista.
    /// </summary>
    Task<byte[]?> GetThumbnailAsync(string identificador, int lado = 320, CancellationToken ct = default);
}
