using System.ComponentModel.DataAnnotations;

namespace YoEstuveAqui.Maui.Models;

/// <summary>
/// Foto geolocalizada. Equivale a la clase <c>GeoFoto</c> del proyecto Windows Phone,
/// pero ahora se persiste con EF Core + SQLite en lugar de LINQ to SQL.
/// </summary>
public class GeoFoto
{
    [Key]
    public int Id { get; set; }

    public double Latitud { get; set; }

    public double Longitud { get; set; }

    public double Altura { get; set; }

    public string? NToponimo { get; set; }

    [Required]
    [MaxLength(512)]
    public string NombreFoto { get; set; } = string.Empty;

    /// <summary>
    /// Clave de la foto dentro de la plataforma (ruta en Windows, URI
    /// <c>content://</c> en Android, <c>localIdentifier</c> en iOS). Permite
    /// volver a abrir el archivo original sin copiarlo a la base de datos.
    /// </summary>
    [MaxLength(1024)]
    public string? Identificador { get; set; }

    public DateTime Fecha { get; set; }
}
