using System.Security.Claims;

namespace Sigep.Api.Autenticacion;

public sealed record Usuario(string Id, string Nombre, string Correo, string Rol)
{
    public const string RolAdministrador = "Administrador";
    public const string RolLector = "Lector";

    public bool EsAdministrador => Rol == "administrador";

    public static Usuario DesdeClaims(ClaimsPrincipal principal)
    {
        var correo = principal.FindFirstValue("preferred_username") ?? principal.FindFirstValue("email") ?? "";
        var rol = principal.IsInRole(RolAdministrador) ? "administrador"
            : principal.IsInRole(RolLector) ? "lector"
            : "";
        return new Usuario(
            principal.FindFirstValue("oid") ?? principal.FindFirstValue("sub") ?? "",
            principal.FindFirstValue("name") ?? correo,
            correo,
            rol);
    }
}
