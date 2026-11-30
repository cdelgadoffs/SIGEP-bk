using System.Data;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Sigep.Api.Autenticacion;
using Sigep.Core;
using Sigep.Core.Accesos;
using Sigep.Data;
using Sigep.Data.Entidades;

namespace Sigep.Api.Usuarios;

public sealed record RegistrarUsuarioSolicitud(int? Expediente, string? Nombre, string? Correo, string? Rol);

public sealed record EditarUsuarioSolicitud(int? Version, string? Nombre, string? Correo, string? Rol, bool? Activo);

public sealed record UsuarioRespuesta(
    string Id, int Expediente, string Nombre, string? Correo, string Rol, bool Activo, int Version,
    DateTimeOffset CreadoEn, string CreadoPor, DateTimeOffset ModificadoEn, string ModificadoPor);

public sealed record EventoAccesoRespuesta(
    string Id, string Accion, string UsuarioId, string UsuarioNombre, int Expediente,
    JsonNode? Antes, JsonNode? Despues, string AutorId, string AutorNombre, DateTimeOffset Fecha);

public sealed class ServicioUsuarios(SigepDbContext db, AdministracionTi ti, TimeProvider tiempo)
{
    public async Task<IReadOnlyList<UsuarioRespuesta>> ListarAsync(CancellationToken cancelacion) =>
        [.. (await db.Usuarios.AsNoTracking().OrderBy(u => u.Nombre).ThenBy(u => u.Expediente).ToListAsync(cancelacion)).Select(Respuesta)];

    public async Task<IReadOnlyList<EventoAccesoRespuesta>> ListarBitacoraAsync(CancellationToken cancelacion) =>
        [.. (await db.BitacoraAccesos.AsNoTracking().OrderByDescending(b => b.Secuencia).ToListAsync(cancelacion)).Select(Respuesta)];

    public async Task<UsuarioRespuesta> RegistrarAsync(RegistrarUsuarioSolicitud s, Usuario autor, CancellationToken cancelacion)
    {
        var datos = ReglasAccesos.ValidarNuevo(s.Expediente, s.Nombre, s.Correo, s.Rol, ti.Expedientes);
        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancelacion);
        if (await db.Usuarios.AnyAsync(u => u.Expediente == datos.Expediente, cancelacion))
        {
            throw Duplicado("Ya existe un usuario con ese expediente.");
        }
        var ahora = tiempo.GetUtcNow();
        var entidad = new UsuarioEntidad
        {
            Id = $"usr_{Guid.NewGuid()}",
            Expediente = datos.Expediente,
            Nombre = datos.Nombre,
            Correo = datos.Correo,
            Rol = datos.Rol,
            CreadoEn = ahora,
            CreadoPor = autor.Id,
            ModificadoEn = ahora,
            ModificadoPor = autor.Id,
        };
        db.Usuarios.Add(entidad);
        db.BitacoraAccesos.Add(Evento(entidad, ReglasAccesos.Registro(datos), autor, ahora));
        await GuardarAsync(transaccion, cancelacion);
        return Respuesta(entidad);
    }

    public async Task<UsuarioRespuesta> EditarAsync(string id, EditarUsuarioSolicitud s, Usuario autor, CancellationToken cancelacion)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancelacion);
        var entidad = await db.Usuarios.SingleOrDefaultAsync(u => u.Id == id, cancelacion)
            ?? throw new ReglaException("NO_ENCONTRADO", "El usuario no existe.");
        if (s.Version != entidad.Version)
        {
            throw new ReglaException("CONFLICTO", "Otra persona modificó estos datos. Vuelve a cargarlos e inténtalo de nuevo.");
        }
        var actual = new DatosUsuario(entidad.Expediente, entidad.Nombre, entidad.Correo, entidad.Rol, entidad.Activo);
        var nuevo = ReglasAccesos.Aplicar(actual, new CambiosUsuario(s.Nombre, s.Correo, s.Rol, s.Activo));
        var hayOtro = await db.Usuarios.AnyAsync(u => u.Id != id && u.Activo && u.Rol == Roles.Administrador, cancelacion);
        ReglasAccesos.ValidarCambio(actual, nuevo, autor.Id == id, hayOtro);

        var cambios = ReglasAccesos.Cambios(actual, nuevo);
        if (cambios.Count == 0) return Respuesta(entidad);

        var ahora = tiempo.GetUtcNow();
        entidad.Nombre = nuevo.Nombre;
        entidad.Correo = nuevo.Correo;
        entidad.Rol = nuevo.Rol;
        entidad.Activo = nuevo.Activo;
        entidad.Version += 1;
        entidad.ModificadoEn = ahora;
        entidad.ModificadoPor = autor.Id;
        db.BitacoraAccesos.AddRange(cambios.Select(c => Evento(entidad, c, autor, ahora)));
        await GuardarAsync(transaccion, cancelacion);
        return Respuesta(entidad);
    }

    private async Task GuardarAsync(
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaccion, CancellationToken cancelacion)
    {
        try
        {
            await db.SaveChangesAsync(cancelacion);
            await transaccion.CommitAsync(cancelacion);
        }
        catch (DbUpdateException e) when (e.GetBaseException() is SqlException { Number: 2601 or 2627 })
        {
            throw Duplicado("Ya existe un usuario con ese expediente o correo.");
        }
    }

    private static ReglaException Duplicado(string mensaje) => new("DUPLICADO", mensaje);

    private static EventoAccesoEntidad Evento(UsuarioEntidad u, CambioAcceso cambio, Usuario autor, DateTimeOffset fecha) => new()
    {
        Accion = cambio.Accion,
        UsuarioId = u.Id,
        UsuarioNombre = u.Nombre,
        Expediente = u.Expediente,
        Antes = cambio.Antes is null ? null : JsonSerializer.Serialize(cambio.Antes),
        Despues = JsonSerializer.Serialize(cambio.Despues),
        AutorId = autor.Id,
        AutorNombre = autor.Nombre,
        Fecha = fecha,
    };

    private static UsuarioRespuesta Respuesta(UsuarioEntidad u) => new(
        u.Id, u.Expediente, u.Nombre, u.Correo, u.Rol, u.Activo, u.Version,
        u.CreadoEn.ToUniversalTime(), u.CreadoPor, u.ModificadoEn.ToUniversalTime(), u.ModificadoPor);

    private static EventoAccesoRespuesta Respuesta(EventoAccesoEntidad b) => new(
        $"evt_{b.Secuencia}", b.Accion, b.UsuarioId, b.UsuarioNombre, b.Expediente,
        b.Antes is null ? null : JsonNode.Parse(b.Antes), b.Despues is null ? null : JsonNode.Parse(b.Despues),
        b.AutorId, b.AutorNombre, b.Fecha.ToUniversalTime());
}
