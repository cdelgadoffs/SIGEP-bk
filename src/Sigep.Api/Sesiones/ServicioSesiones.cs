using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Sigep.Api.Autenticacion;
using Sigep.Api.Comun;
using Sigep.Core.Sesiones;
using Sigep.Data;
using Sigep.Data.Entidades;

namespace Sigep.Api.Sesiones;

public sealed record SesionRespuesta(
    string Id,
    string Tipo,
    int? NumeroSesion,
    string Estado,
    bool Celebrada,
    DateTimeOffset? CelebradaEn,
    DateTimeOffset? HoraInicio,
    DateTimeOffset? HoraFin,
    bool EnCurso,
    bool ListaCerrada,
    JsonNode? ActaBloques,
    JsonNode? Asistentes,
    int Version);

public sealed class ServicioSesiones(SigepDbContext db, RelojServidor reloj)
{
    public async Task<IReadOnlyList<SesionRespuesta>> ListarAsync(Usuario usuario, CancellationToken cancelacion)
    {
        var entidades = await db.Sesiones.AsNoTracking().ToListAsync(cancelacion);
        var porFecha = entidades.ToDictionary(e => e.Fecha);
        var calculadas = ReglasSesion.CalcularEstados(entidades.Select(ADominio), reloj.Hoy());
        return [.. calculadas.Select(c => Respuesta(porFecha[c.Sesion.Fecha], c, usuario))];
    }

    public static Sesion ADominio(SesionEntidad e) => new(e.Fecha, e.Tipo, e.Celebrada, e.NumeroAncla);

    private static SesionRespuesta Respuesta(SesionEntidad e, SesionCalculada c, Usuario usuario) => new(
        e.Fecha.ToString("yyyy-MM-dd"),
        e.Tipo == TipoSesion.Extraordinaria ? "extraordinaria" : "ordinaria",
        c.NumeroSesion,
        Estado(c.Estado),
        e.Celebrada,
        e.CelebradaEn?.ToUniversalTime(),
        e.HoraInicio?.ToUniversalTime(),
        e.HoraFin?.ToUniversalTime(),
        e.HoraInicio is not null && !e.Celebrada,
        e.ListaCerrada,
        e.Celebrada && usuario.EsAdministrador ? Json(e.ActaBloques) ?? new JsonObject() : null,
        e.Celebrada ? Json(e.Asistentes) : null,
        e.Version);

    private static string Estado(EstadoSesion estado) => estado switch
    {
        EstadoSesion.Celebrada => "celebrada",
        EstadoSesion.Proxima => "proxima",
        EstadoSesion.NoCelebrada => "no-celebrada",
        _ => "pendiente",
    };

    private static JsonNode? Json(string? texto) => texto is null ? null : JsonNode.Parse(texto);
}
