using Microsoft.EntityFrameworkCore;
using YoEstuveAqui.Maui.Models;

namespace YoEstuveAqui.Maui.Data;

public sealed class PhotoRepository : IPhotoRepository
{
    private readonly IDbContextFactory<PhotoDbContext> _factory;
    private bool _databaseCreated;

    public PhotoRepository(IDbContextFactory<PhotoDbContext> factory)
        => _factory = factory;

    public async Task<IReadOnlyList<GeoFoto>> GetAllAsync(CancellationToken ct = default)
    {
        await using var db = await CreateContextAsync(ct);
        return await db.Fotos
            .AsNoTracking()
            .OrderBy(f => f.Id)
            .ToListAsync(ct);
    }

    public async Task<GeoFoto?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        await using var db = await CreateContextAsync(ct);
        return await db.Fotos
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.Id == id, ct);
    }

    public async Task<bool> ExistsByNameAsync(string nombreFoto, CancellationToken ct = default)
    {
        await using var db = await CreateContextAsync(ct);
        return await db.Fotos.AnyAsync(f => f.NombreFoto == nombreFoto, ct);
    }

    public async Task AddAsync(GeoFoto foto, CancellationToken ct = default)
    {
        await using var db = await CreateContextAsync(ct);
        db.Fotos.Add(foto);
        await db.SaveChangesAsync(ct);
    }

    public async Task ClearAsync(CancellationToken ct = default)
    {
        await using var db = await CreateContextAsync(ct);
        await db.Fotos.ExecuteDeleteAsync(ct);
    }

    public async Task<int> CountAsync(CancellationToken ct = default)
    {
        await using var db = await CreateContextAsync(ct);
        return await db.Fotos.CountAsync(ct);
    }

    private async Task<PhotoDbContext> CreateContextAsync(CancellationToken ct)
    {
        var db = await _factory.CreateDbContextAsync(ct);

        if (!_databaseCreated)
        {
            await db.Database.EnsureCreatedAsync(ct);
            _databaseCreated = true;
        }

        return db;
    }
}
