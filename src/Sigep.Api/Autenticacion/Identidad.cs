using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Sigep.Core.Accesos;
using Sigep.Data;

namespace Sigep.Api.Autenticacion;

public sealed record Identidad(string Origen, string? Oid, int? Expediente, string Nombre, string Correo)
{
    public static Identidad Siseg(int expediente, string nombre, string correo) => new("siseg", null, expediente, nombre, correo);

    public static Identidad Entra(string oid, string nombre, string correo) => new("entra", oid, null, nombre, correo);
}

public interface IProveedorIdentidad
{
    string Esquema { get; }

    Identidad? Obtener(HttpContext contexto);
}

public sealed class ResolucionUsuario(RequestDelegate siguiente)
{
    public async Task InvokeAsync(
        HttpContext contexto, SigepDbContext db, AdministracionTi ti, IEnumerable<IProveedorIdentidad> proveedores)
    {
        var esquema = contexto.Features.Get<IAuthenticateResultFeature>()?.AuthenticateResult?.Ticket?.AuthenticationScheme;
        if (esquema is not null)
        {
            var identidad = proveedores.FirstOrDefault(p => p.Esquema == esquema)?.Obtener(contexto);
            var usuario = identidad is null ? null : await ResolverAsync(identidad, db, ti, contexto.RequestAborted);
            contexto.User = usuario?.APrincipal() ?? new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity());
        }
        await siguiente(contexto);
    }

    private static async Task<Usuario> ResolverAsync(
        Identidad identidad, SigepDbContext db, AdministracionTi ti, CancellationToken cancelacion)
    {
        if (ti.Buscar(identidad) is { } persona)
        {
            return new Usuario($"ti:{persona.Clave}", persona.Nombre, identidad.Correo, Roles.AdministradorTi, identidad.Origen);
        }
        if (identidad.Expediente is { } expediente)
        {
            var registro = await db.Usuarios.AsNoTracking()
                .SingleOrDefaultAsync(u => u.Expediente == expediente && u.Activo, cancelacion);
            if (registro is not null)
            {
                return new Usuario(registro.Id, registro.Nombre, registro.Correo ?? identidad.Correo, registro.Rol, identidad.Origen);
            }
        }
        var clave = identidad.Oid ?? identidad.Expediente?.ToString();
        return new Usuario($"{identidad.Origen}:{clave}", identidad.Nombre, identidad.Correo, null, identidad.Origen);
    }
}
