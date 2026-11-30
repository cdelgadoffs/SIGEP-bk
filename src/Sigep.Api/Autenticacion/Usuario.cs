using System.Security.Claims;
using Sigep.Core.Accesos;

namespace Sigep.Api.Autenticacion;

public sealed record Usuario(string Id, string Nombre, string Correo, string? Rol, string Origen)
{
    private const string ClaimId = "sigep:id";
    private const string ClaimNombre = "sigep:nombre";
    private const string ClaimCorreo = "sigep:correo";
    private const string ClaimRol = "sigep:rol";
    private const string ClaimOrigen = "sigep:origen";

    public bool EsAdministrador => Rol == Roles.Administrador;

    public ClaimsPrincipal APrincipal()
    {
        var claims = new List<Claim>
        {
            new(ClaimId, Id), new(ClaimNombre, Nombre), new(ClaimCorreo, Correo), new(ClaimOrigen, Origen),
        };
        if (Rol is not null) claims.Add(new Claim(ClaimRol, Rol));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Sigep", ClaimNombre, ClaimRol));
    }

    public static Usuario DesdeClaims(ClaimsPrincipal principal) => new(
        principal.FindFirstValue(ClaimId) ?? "",
        principal.FindFirstValue(ClaimNombre) ?? "",
        principal.FindFirstValue(ClaimCorreo) ?? "",
        principal.FindFirstValue(ClaimRol),
        principal.FindFirstValue(ClaimOrigen) ?? "");
}
