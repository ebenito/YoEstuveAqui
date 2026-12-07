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

    Task<bool> ExistsByNameAsync(string nombreFoto, CancellationToken ct = default);

    Task AddAsync(GeoFoto foto, CancellationToken ct = default);

    Task ClearAsync(CancellationToken ct = default);

    Task<int> CountAsync(CancellationToken ct = default);
}
