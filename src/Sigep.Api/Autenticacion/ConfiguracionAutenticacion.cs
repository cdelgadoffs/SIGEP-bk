using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.IdentityModel.JsonWebTokens;
using Sigep.Api.Comun;
using Sigep.Core.Accesos;

namespace Sigep.Api.Autenticacion;

public static class ConfiguracionAutenticacion
{
    public const string PoliticaAutenticado = "Autenticado";
    public const string PoliticaGestionUsuarios = "GestionUsuarios";
    public const string PoliticaUsuario = "Usuario";
    public const string PoliticaAdministrador = "Administrador";

    private const string EsquemaSelector = "Selector";

    public static void AgregarAutenticacion(this WebApplicationBuilder builder)
    {
        var modoSiseg = builder.Configuration["Siseg:Modo"] ?? "desactivado";
        var esquemaSiseg = modoSiseg switch
        {
            "real" => SisegInstitucional.NombreEsquema,
            "simulado" => SisegSimulado.NombreEsquema,
            "desactivado" => null,
            _ => throw new InvalidOperationException($"Siseg:Modo no reconocido: «{modoSiseg}»."),
        };
        var emisorEntra = EntraId.Emisor(builder.Configuration);

        var autenticacion = builder.Services.AddAuthentication(EsquemaSelector)
            .AddPolicyScheme(EsquemaSelector, null, opciones => opciones.ForwardDefaultSelector = contexto =>
            {
                var emisor = EmisorSinVerificar(contexto);
                return esquemaSiseg is null || emisor is null || emisor == emisorEntra ? EntraId.NombreEsquema : esquemaSiseg;
            });

        EntraId.Agregar(autenticacion, builder);
        if (modoSiseg == "real") SisegInstitucional.Agregar(autenticacion, builder);
        if (modoSiseg == "simulado") SisegSimulado.Agregar(autenticacion, builder);

        builder.Services.AddSingleton(new AdministracionTi(
            builder.Configuration.GetSection("AdministracionTI").Get<PersonaTi[]>() ?? []));

        builder.Services.AddAuthorizationBuilder()
            .AddPolicy(PoliticaAutenticado, p => p.RequireAuthenticatedUser())
            .AddPolicy(PoliticaGestionUsuarios, p => p.RequireAuthenticatedUser().RequireRole(Roles.AdministradorTi, Roles.Administrador))
            .AddPolicy(PoliticaUsuario, p => p.RequireAuthenticatedUser().RequireRole(Roles.Administrador, Roles.Lector))
            .AddPolicy(PoliticaAdministrador, p => p.RequireAuthenticatedUser().RequireRole(Roles.Administrador));

        builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, RespuestaAutorizacion>();
    }

    private static string? EmisorSinVerificar(HttpContext contexto)
    {
        var encabezado = contexto.Request.Headers.Authorization.ToString();
        if (!encabezado.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return null;
        try
        {
            return new JsonWebToken(encabezado["Bearer ".Length..].Trim()).Issuer;
        }
        catch (Exception e) when (e is ArgumentException or Microsoft.IdentityModel.Tokens.SecurityTokenException)
        {
            return "";
        }
    }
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
