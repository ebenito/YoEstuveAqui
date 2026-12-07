namespace YoEstuveAqui.Maui.Services;

/// <summary>
/// Acceso a la galería de fotos.
///
/// Implementación de arranque basada en el selector de ficheros de MAUI: es
/// multiplataforma y no necesita permisos especiales. Para reproducir el
/// comportamiento original (rastrear automáticamente toda la "camera roll"),
/// crea implementaciones por plataforma de esta interfaz:
///   - Android: MediaStore.Images.Media (READ_MEDIA_IMAGES)
///   - iOS/MacCatalyst: Photos.PHPhotoLibrary / PHAsset
///   - Windows: KnownFolders.PicturesLibrary
/// </summary>
public interface IPhotoLibraryService
{
    /// <summary>Abre el selector de fotos y devuelve los nombres elegidos.</summary>
    Task<IReadOnlyList<string>> PickPhotosAsync(CancellationToken ct = default);

    /// <summary>
    /// Devuelve los bytes de una foto ya leída en esta sesión. De momento el
    /// servicio cachea en memoria lo que el usuario selecciona; para resolver
    /// fotos entre arranques hace falta la implementación por plataforma.
    /// </summary>
    Task<byte[]?> GetBytesAsync(string nombreFoto, CancellationToken ct = default);
}
