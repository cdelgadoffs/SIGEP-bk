using System.Security.Claims;
using Sigep.Api.Autenticacion;

namespace Sigep.Api.Endpoints;

public static class UsuarioEndpoints
{
    public static void MapearUsuario(this RouteGroupBuilder grupo) =>
        grupo.MapGet("/info/usuario", (ClaimsPrincipal principal) => Results.Ok(Usuario.DesdeClaims(principal)));
}
