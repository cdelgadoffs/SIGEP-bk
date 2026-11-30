using System.Security.Claims;
using Sigep.Api.Autenticacion;
using Sigep.Api.Usuarios;

namespace Sigep.Api.Endpoints;

public static class UsuarioEndpoints
{
    public static void MapearUsuario(this WebApplication app) =>
        app.MapGet("/info/usuario", (ClaimsPrincipal principal) => Results.Ok(Usuario.DesdeClaims(principal)))
            .RequireAuthorization(ConfiguracionAutenticacion.PoliticaAutenticado);

    public static void MapearUsuarios(this WebApplication app)
    {
        var grupo = app.MapGroup("").RequireAuthorization(ConfiguracionAutenticacion.PoliticaGestionUsuarios);

        grupo.MapGet("/usuarios", async (ServicioUsuarios servicio, CancellationToken c) =>
            Results.Ok(await servicio.ListarAsync(c)));

        grupo.MapPost("/usuarios", async (RegistrarUsuarioSolicitud solicitud, ServicioUsuarios servicio,
            ClaimsPrincipal principal, CancellationToken c) =>
            Results.Ok(await servicio.RegistrarAsync(solicitud, Usuario.DesdeClaims(principal), c)));

        grupo.MapPut("/usuarios/{id}", async (string id, EditarUsuarioSolicitud solicitud, ServicioUsuarios servicio,
            ClaimsPrincipal principal, CancellationToken c) =>
            Results.Ok(await servicio.EditarAsync(id, solicitud, Usuario.DesdeClaims(principal), c)));

        grupo.MapGet("/bitacora-accesos", async (ServicioUsuarios servicio, CancellationToken c) =>
            Results.Ok(await servicio.ListarBitacoraAsync(c)));
    }

    public static void MapearSisegSimulado(this WebApplication app)
    {
        if (app.Services.GetService<SisegSimulado>() is null) return;
        app.MapPost("/siseg-simulado/jwt", (CredencialesSiseg credenciales) =>
            Results.Ok(SisegSimulado.IniciarSesion(credenciales)));
        app.MapPost("/siseg-simulado/jwt/refrescar", async (RefrescoSiseg solicitud) =>
            Results.Ok(await SisegSimulado.RefrescarAsync(solicitud)));
    }
}
