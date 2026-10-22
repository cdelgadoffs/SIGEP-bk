using System.Security.Claims;
using Sigep.Api.Autenticacion;
using Sigep.Api.Sesiones;

namespace Sigep.Api.Endpoints;

public static class SesionesEndpoints
{
    public static void MapearSesiones(this RouteGroupBuilder grupo) =>
        grupo.MapGet("/sesiones", async (ServicioSesiones sesiones, ClaimsPrincipal principal, CancellationToken cancelacion) =>
            Results.Ok(await sesiones.ListarAsync(Usuario.DesdeClaims(principal), cancelacion)));
}
