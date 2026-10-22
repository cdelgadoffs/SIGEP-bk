using System.Security.Claims;
using Sigep.Api.Autenticacion;
using Sigep.Api.Calendarios;

namespace Sigep.Api.Endpoints;

public static class CalendariosEndpoints
{
    public static void MapearCalendarios(this RouteGroupBuilder grupo)
    {
        var calendarios = grupo.MapGroup("/calendarios/{anio:int}");

        calendarios.MapGet("", async (int anio, ServicioCalendario servicio, CancellationToken c) =>
            await servicio.ObtenerAsync(anio, c) is { } calendario
                ? Results.Ok(calendario)
                : Results.Text("null", "application/json"));

        calendarios.MapGet("/generaciones", async (int anio, ServicioCalendario servicio, CancellationToken c) =>
            Results.Ok(await servicio.ListarGeneracionesAsync(anio, c)));

        var escritura = calendarios.MapGroup("").RequireAuthorization(ConfiguracionAutenticacion.PoliticaAdministrador);

        escritura.MapGet("/resumen-archivo", async (int anio, ServicioCalendario servicio, CancellationToken c) =>
            Results.Ok(await servicio.ResumenArchivoAsync(anio, c)));

        escritura.MapPost("/generar", async (int anio, GenerarCalendarioSolicitud solicitud,
            ServicioCalendario servicio, ClaimsPrincipal principal, CancellationToken c) =>
            Results.Ok(await servicio.GenerarAsync(anio, solicitud, Usuario.DesdeClaims(principal), c)));

        escritura.MapPost("/asuetos", async (int anio, AsuetoDto solicitud,
            ServicioCalendario servicio, ClaimsPrincipal principal, CancellationToken c) =>
            Results.Ok(await servicio.AgregarAsuetoAsync(anio, solicitud, Usuario.DesdeClaims(principal), c)));

        escritura.MapDelete("/asuetos/{fecha}", async (int anio, string fecha,
            ServicioCalendario servicio, ClaimsPrincipal principal, CancellationToken c) =>
            Results.Ok(await servicio.QuitarAsuetoAsync(anio, fecha, Usuario.DesdeClaims(principal), c)));
    }
}
