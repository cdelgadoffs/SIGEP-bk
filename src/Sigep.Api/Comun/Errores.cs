using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Sigep.Core;

namespace Sigep.Api.Comun;

public sealed record ErrorApi(string Codigo, string Mensaje);

public static class Errores
{
    public static int EstadoHttp(string codigo) => codigo switch
    {
        "VALIDACION" => StatusCodes.Status400BadRequest,
        "NO_AUTORIZADO" => StatusCodes.Status403Forbidden,
        "NO_ENCONTRADO" => StatusCodes.Status404NotFound,
        "ERROR_SERVIDOR" => StatusCodes.Status500InternalServerError,
        _ => StatusCodes.Status409Conflict,
    };

    public static void UsarManejoDeErrores(this WebApplication app)
    {
        app.UseExceptionHandler(rama => rama.Run(async contexto =>
        {
            var error = contexto.Features.Get<IExceptionHandlerFeature>()?.Error;
            var (codigo, mensaje) = error switch
            {
                ReglaException regla => (regla.Codigo, regla.Message),
                BadHttpRequestException => ("VALIDACION", "La solicitud no tiene el formato esperado."),
                DbUpdateConcurrencyException => ("CONFLICTO", "Otra persona modificó estos datos. Vuelve a cargarlos e inténtalo de nuevo."),
                _ => ("ERROR_SERVIDOR", "Ocurrió un error en el servidor."),
            };
            contexto.Response.StatusCode = EstadoHttp(codigo);
            await contexto.Response.WriteAsJsonAsync(new ErrorApi(codigo, mensaje));
        }));
    }
}
