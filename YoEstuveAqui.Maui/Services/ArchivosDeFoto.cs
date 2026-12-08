namespace YoEstuveAqui.Maui.Services;

/// <summary>
/// Utilidades comunes para recorrer carpetas de fotos. Se usan tanto al
/// escanear la galería del dispositivo como al añadir una carpeta concreta.
/// </summary>
internal static class ArchivosDeFoto
{
    private static readonly string[] Extensiones =
    [
        ".jpg", ".jpeg", ".jpe", ".png", ".tif", ".tiff",
        ".heic", ".heif", ".webp", ".bmp", ".gif"
    ];

    public static bool EsImagen(string ruta) =>
        Extensiones.Contains(Path.GetExtension(ruta), StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Recorre la carpeta y sus subcarpetas y devuelve solo los archivos de
    /// imagen. Las carpetas inaccesibles se ignoran para que una carpeta del
    /// sistema no interrumpa el escaneo.
    /// </summary>
    public static IEnumerable<string> Enumerar(string carpeta)
    {
        if (!Directory.Exists(carpeta))
            yield break;

        var opciones = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.System | FileAttributes.Hidden
        };

        foreach (var ruta in Directory.EnumerateFiles(carpeta, "*", opciones))
        {
            if (EsImagen(ruta))
                yield return ruta;
        }
    }
}
