using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Sigep.Api.Comun;

namespace Sigep.Api.Autenticacion;

public static class ConfiguracionAutenticacion
{
    public const string PoliticaUsuario = "Usuario";
    public const string PoliticaAdministrador = "Administrador";

    public static void AgregarAutenticacion(this WebApplicationBuilder builder)
    {
        var entra = builder.Configuration.GetSection("Entra");
        var tenantId = entra["TenantId"];
        var clientId = entra["ClientId"];
        var scope = entra["Scope"] ?? "acceso";

        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(opciones =>
            {
                opciones.Authority = $"https://login.microsoftonline.com/{tenantId}/v2.0";
                opciones.MapInboundClaims = false;
                opciones.TokenValidationParameters.ValidAudiences = [clientId, $"api://{clientId}"];
                opciones.TokenValidationParameters.ValidIssuer = $"https://login.microsoftonline.com/{tenantId}/v2.0";
                opciones.TokenValidationParameters.NameClaimType = "name";
                opciones.TokenValidationParameters.RoleClaimType = "roles";
            });

        builder.Services.AddAuthorizationBuilder()
            .AddPolicy(PoliticaUsuario, p => p
                .RequireAuthenticatedUser()
                .RequireAssertion(c => TieneScope(c, scope))
                .RequireRole(Usuario.RolAdministrador, Usuario.RolLector))
            .AddPolicy(PoliticaAdministrador, p => p
                .RequireAuthenticatedUser()
                .RequireAssertion(c => TieneScope(c, scope))
                .RequireRole(Usuario.RolAdministrador));

        builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, RespuestaAutorizacion>();
    }

    private static bool TieneScope(AuthorizationHandlerContext contexto, string scope) =>
        contexto.User.FindAll("scp").SelectMany(c => c.Value.Split(' ')).Contains(scope);
}

public sealed class RespuestaAutorizacion : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _predeterminado = new();

    public async Task HandleAsync(RequestDelegate siguiente, HttpContext contexto, AuthorizationPolicy politica, PolicyAuthorizationResult resultado)
    {
        if (resultado.Challenged)
        {
            contexto.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await contexto.Response.WriteAsJsonAsync(new ErrorApi("NO_AUTORIZADO", "Inicia sesión para continuar."));
            return;
        }
        if (resultado.Forbidden)
        {
            contexto.Response.StatusCode = StatusCodes.Status403Forbidden;
            await contexto.Response.WriteAsJsonAsync(new ErrorApi("NO_AUTORIZADO", "Tu cuenta no tiene permiso para esta operación."));
            return;
        }
        await _predeterminado.HandleAsync(siguiente, contexto, politica, resultado);
    }
}
