using System.Data;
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

    public async Task<bool> ExistsAsync(string identificador, CancellationToken ct = default)
    {
        await using var db = await CreateContextAsync(ct);
        return await db.Fotos.AnyAsync(f => f.Identificador == identificador, ct);
    }

    public async Task AddAsync(GeoFoto foto, CancellationToken ct = default)
    {
        await using var db = await CreateContextAsync(ct);
        db.Fotos.Add(foto);
        await db.SaveChangesAsync(ct);
    }

    public async Task AddRangeAsync(IReadOnlyList<GeoFoto> fotos, CancellationToken ct = default)
    {
        if (fotos.Count == 0)
            return;

        await using var db = await CreateContextAsync(ct);
        db.Fotos.AddRange(fotos);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateRangeAsync(IReadOnlyList<GeoFoto> fotos, CancellationToken ct = default)
    {
        if (fotos.Count == 0)
            return;

        await using var db = await CreateContextAsync(ct);
        db.Fotos.UpdateRange(fotos);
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
            await ActualizarEsquemaAsync(db, ct);
            _databaseCreated = true;
        }

        return db;
    }

    /// <summary>
    /// Las bases creadas con la primera versión del proyecto guardaban solo el
    /// nombre de la foto. <c>EnsureCreated</c> no modifica una base existente, y
    /// SQLite no admite añadir columnas desde el modelo, así que aquí se añade
    /// <c>Identificador</c> y se cambia el índice único de nombre a identificador.
    /// </summary>
    private static async Task ActualizarEsquemaAsync(PhotoDbContext db, CancellationToken ct)
    {
        var conexion = db.Database.GetDbConnection();
        var yaAbierta = conexion.State == ConnectionState.Open;

        if (!yaAbierta)
            await conexion.OpenAsync(ct);

        try
        {
            if (!await ExisteColumnaAsync(conexion, "Fotos", "Identificador", ct))
            {
                await db.Database.ExecuteSqlRawAsync(
                    "ALTER TABLE \"Fotos\" ADD COLUMN \"Identificador\" TEXT NULL;", ct);

                // Las fotos antiguas se localizaban por nombre: lo reutilizamos
                // como identificador para que sigan abriéndose.
                await db.Database.ExecuteSqlRawAsync(
                    "UPDATE \"Fotos\" SET \"Identificador\" = \"NombreFoto\" WHERE \"Identificador\" IS NULL;", ct);
            }

            await db.Database.ExecuteSqlRawAsync("DROP INDEX IF EXISTS \"IX_Fotos_NombreFoto\";", ct);
            await db.Database.ExecuteSqlRawAsync(
                "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_Fotos_Identificador\" ON \"Fotos\" (\"Identificador\");", ct);
        }
        finally
        {
            if (!yaAbierta)
                await conexion.CloseAsync();
        }
    }

    private static async Task<bool> ExisteColumnaAsync(
        System.Data.Common.DbConnection conexion,
        string tabla,
        string columna,
        CancellationToken ct)
    {
        await using var comando = conexion.CreateCommand();
        comando.CommandText = $"PRAGMA table_info(\"{tabla}\");";

        await using var lector = await comando.ExecuteReaderAsync(ct);
        while (await lector.ReadAsync(ct))
        {
            if (string.Equals(lector.GetString(1), columna, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}
