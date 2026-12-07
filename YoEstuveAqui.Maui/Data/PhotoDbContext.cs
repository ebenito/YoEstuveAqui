using Microsoft.EntityFrameworkCore;
using YoEstuveAqui.Maui.Models;

namespace YoEstuveAqui.Maui.Data;

/// <summary>
/// Contexto de EF Core que sustituye al antiguo <c>FotosDataContext</c> (LINQ to SQL / .sdf).
/// La base de datos es un fichero SQLite dentro de <see cref="FileSystem.AppDataDirectory"/>.
/// </summary>
public class PhotoDbContext : DbContext
{
    public PhotoDbContext(DbContextOptions<PhotoDbContext> options)
        : base(options)
    {
    }

    public DbSet<GeoFoto> Fotos => Set<GeoFoto>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<GeoFoto>(entity =>
        {
            entity.ToTable("Fotos");
            entity.HasIndex(e => e.Identificador).IsUnique();
        });
    }
}
