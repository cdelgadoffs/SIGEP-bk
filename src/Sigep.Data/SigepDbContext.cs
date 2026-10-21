using Microsoft.EntityFrameworkCore;
using Sigep.Core.Sesiones;
using Sigep.Data.Entidades;

namespace Sigep.Data;

public sealed class SigepDbContext(DbContextOptions<SigepDbContext> options) : DbContext(options)
{
    public const string Collation = "Modern_Spanish_100_CI_AI";

    public DbSet<CatalogoFila> Catalogos => Set<CatalogoFila>();
    public DbSet<SesionEntidad> Sesiones => Set<SesionEntidad>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.UseCollation(Collation);

        modelBuilder.Entity<CatalogoFila>(e =>
        {
            e.ToTable("Catalogos");
            e.HasKey(c => new { c.Catalogo, c.Id });
            e.Property(c => c.Catalogo).HasMaxLength(50);
            e.Property(c => c.Id).HasMaxLength(100);
            e.Property(c => c.Datos).HasColumnType("json");
        });

        modelBuilder.Entity<SesionEntidad>(e =>
        {
            e.ToTable("Sesiones");
            e.HasKey(s => s.Fecha);
            e.Property(s => s.Fecha).HasColumnType("date");
            e.Property(s => s.Tipo)
                .HasConversion(t => t == TipoSesion.Extraordinaria ? "extraordinaria" : "ordinaria",
                    v => v == "extraordinaria" ? TipoSesion.Extraordinaria : TipoSesion.Ordinaria)
                .HasMaxLength(20)
                .IsUnicode(false);
            e.Property(s => s.FijosTratados).HasColumnType("json");
            e.Property(s => s.Version).IsRowVersion();
            e.ToTable(t => t.HasCheckConstraint("CK_Sesiones_Tipo", "[Tipo] IN ('ordinaria', 'extraordinaria')"));
        });
    }
}
