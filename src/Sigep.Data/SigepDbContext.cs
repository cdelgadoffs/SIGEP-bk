using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sigep.Core.Sesiones;
using Sigep.Data.Entidades;

namespace Sigep.Data;

public sealed class SigepDbContext(DbContextOptions<SigepDbContext> options) : DbContext(options)
{
    public const string Collation = "Modern_Spanish_100_CI_AI";

    public DbSet<CatalogoFila> Catalogos => Set<CatalogoFila>();
    public DbSet<SesionEntidad> Sesiones => Set<SesionEntidad>();
    public DbSet<CalendarioEntidad> Calendarios => Set<CalendarioEntidad>();
    public DbSet<GeneracionEntidad> Generaciones => Set<GeneracionEntidad>();
    public DbSet<ArchivoSesionEntidad> ArchivoSesiones => Set<ArchivoSesionEntidad>();
    public DbSet<UsuarioEntidad> Usuarios => Set<UsuarioEntidad>();
    public DbSet<EventoAccesoEntidad> BitacoraAccesos => Set<EventoAccesoEntidad>();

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
            e.ToTable("Sesiones", t => t.HasCheckConstraint("CK_Sesiones_Tipo", "[Tipo] IN ('ordinaria', 'extraordinaria')"));
            e.HasKey(s => s.Fecha);
            ConfigurarSesion(e);
        });

        modelBuilder.Entity<ArchivoSesionEntidad>(e =>
        {
            e.ToTable("ArchivoSesiones");
            e.HasKey(s => new { s.GeneracionId, s.Fecha });
            e.Property(s => s.GeneracionId).HasMaxLength(60).IsUnicode(false);
            e.HasOne<GeneracionEntidad>().WithMany().HasForeignKey(s => s.GeneracionId).OnDelete(DeleteBehavior.Restrict);
            ConfigurarSesion(e);
        });

        modelBuilder.Entity<CalendarioEntidad>(e =>
        {
            e.ToTable("Calendarios", t => t.HasCheckConstraint("CK_Calendarios_DiaSemana", "[DiaSemana] BETWEEN 1 AND 5"));
            e.HasKey(c => c.Anio);
            e.Property(c => c.Anio).ValueGeneratedNever();
            e.Property(c => c.Vacaciones).HasColumnType("json");
            e.Property(c => c.Asuetos).HasColumnType("json");
            e.Property(c => c.ModificadoPor).HasMaxLength(100);
            e.Property(c => c.Version).IsConcurrencyToken();
        });

        modelBuilder.Entity<GeneracionEntidad>(e =>
        {
            e.ToTable("Generaciones");
            e.HasKey(g => g.Id);
            e.Property(g => g.Id).HasMaxLength(60).IsUnicode(false);
            e.Property(g => g.CreadoPor).HasMaxLength(100);
            e.Property(g => g.Calendario).HasColumnType("json");
            e.Property(g => g.Resumen).HasColumnType("json");
            e.HasIndex(g => g.Anio);
        });

        modelBuilder.Entity<UsuarioEntidad>(e =>
        {
            e.ToTable("Usuarios", t =>
            {
                t.HasCheckConstraint("CK_Usuarios_Rol", "[Rol] IN ('administrador', 'lector')");
                t.HasCheckConstraint("CK_Usuarios_Expediente", "[Expediente] > 0");
            });
            e.HasKey(u => u.Id);
            e.Property(u => u.Id).HasMaxLength(60).IsUnicode(false);
            e.Property(u => u.Nombre).HasMaxLength(200);
            e.Property(u => u.Correo).HasMaxLength(254);
            e.Property(u => u.Rol).HasMaxLength(20).IsUnicode(false);
            e.Property(u => u.CreadoPor).HasMaxLength(100);
            e.Property(u => u.ModificadoPor).HasMaxLength(100);
            e.Property(u => u.Version).IsConcurrencyToken();
            e.HasIndex(u => u.Expediente).IsUnique();
            e.HasIndex(u => u.Correo).IsUnique();
        });

        modelBuilder.Entity<EventoAccesoEntidad>(e =>
        {
            e.ToTable("BitacoraAccesos");
            e.HasKey(b => b.Secuencia);
            e.Property(b => b.Accion).HasMaxLength(20).IsUnicode(false);
            e.Property(b => b.UsuarioId).HasMaxLength(60).IsUnicode(false);
            e.HasOne<UsuarioEntidad>().WithMany().HasForeignKey(b => b.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            e.Property(b => b.UsuarioNombre).HasMaxLength(200);
            e.Property(b => b.Antes).HasColumnType("json");
            e.Property(b => b.Despues).HasColumnType("json");
            e.Property(b => b.AutorId).HasMaxLength(100);
            e.Property(b => b.AutorNombre).HasMaxLength(200);
        });
    }

    private static void ConfigurarSesion<T>(EntityTypeBuilder<T> e) where T : DatosSesion
    {
        e.Property(s => s.Fecha).HasColumnType("date");
        e.Property(s => s.Tipo)
            .HasConversion(t => t == TipoSesion.Extraordinaria ? "extraordinaria" : "ordinaria",
                v => v == "extraordinaria" ? TipoSesion.Extraordinaria : TipoSesion.Ordinaria)
            .HasMaxLength(20)
            .IsUnicode(false);
        e.Property(s => s.FijosTratados).HasColumnType("json");
        e.Property(s => s.Asistentes).HasColumnType("json");
        e.Property(s => s.ActaBloques).HasColumnType("json");
        e.Property(s => s.CreadaPor).HasMaxLength(100);
        e.Property(s => s.Version).IsConcurrencyToken().HasDefaultValue(1);
    }
}
