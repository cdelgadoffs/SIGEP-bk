using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;

namespace Sigep.Api.Autenticacion;

public sealed class EntraId : IProveedorIdentidad
{
    public const string NombreEsquema = "Entra";

    public string Esquema => NombreEsquema;

    public Identidad? Obtener(HttpContext contexto)
    {
        var principal = contexto.User;
        if (principal.FindFirstValue("oid") is not { Length: > 0 } oid) return null;
        var correo = principal.FindFirstValue("preferred_username") ?? principal.FindFirstValue("email") ?? "";
        return Identidad.Entra(oid, principal.FindFirstValue("name") ?? correo, correo);
    }

    public static string Emisor(IConfiguration configuracion) =>
        $"https://login.microsoftonline.com/{configuracion["Entra:TenantId"]}/v2.0";

    public static void Agregar(AuthenticationBuilder autenticacion, WebApplicationBuilder builder)
    {
        var entra = builder.Configuration.GetSection("Entra");
        var clientId = entra["ClientId"];
        var scope = entra["Scope"] ?? "acceso";
        var emisor = Emisor(builder.Configuration);

        builder.Services.AddSingleton<IProveedorIdentidad, EntraId>();
        autenticacion.AddJwtBearer(NombreEsquema, opciones =>
        {
            opciones.Authority = emisor;
            opciones.MapInboundClaims = false;
            opciones.TokenValidationParameters.ValidAudiences = [clientId, $"api://{clientId}"];
            opciones.TokenValidationParameters.ValidIssuer = emisor;
            opciones.Events = new()
            {
                OnTokenValidated = contexto =>
                {
                    var scopes = contexto.Principal!.FindAll("scp").SelectMany(c => c.Value.Split(' '));
                    if (!scopes.Contains(scope)) contexto.Fail("El token no incluye el scope del API.");
                    return Task.CompletedTask;
                },
            };
        });
    }
}
