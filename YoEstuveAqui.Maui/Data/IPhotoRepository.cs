using YoEstuveAqui.Maui.Models;

namespace YoEstuveAqui.Maui.Data;

/// <summary>
/// Acceso a las fotos geolocalizadas. Abstrae EF Core para que los ViewModels
/// no dependan directamente del <see cref="PhotoDbContext"/>.
/// </summary>
public interface IPhotoRepository
{
    Task<IReadOnlyList<GeoFoto>> GetAllAsync(CancellationToken ct = default);

    Task<GeoFoto?> GetByIdAsync(int id, CancellationToken ct = default);

    /// <summary>Indica si esa foto de la galería ya está guardada.</summary>
    Task<bool> ExistsAsync(string identificador, CancellationToken ct = default);

    Task AddAsync(GeoFoto foto, CancellationToken ct = default);

    /// <summary>Guarda varias fotos de golpe (el resultado de un escaneo).</summary>
    Task AddRangeAsync(IReadOnlyList<GeoFoto> fotos, CancellationToken ct = default);

    /// <summary>Actualiza fotos ya guardadas (por ejemplo, al reasignarles su identificador).</summary>
    Task UpdateRangeAsync(IReadOnlyList<GeoFoto> fotos, CancellationToken ct = default);

    Task ClearAsync(CancellationToken ct = default);

    Task<int> CountAsync(CancellationToken ct = default);
}
