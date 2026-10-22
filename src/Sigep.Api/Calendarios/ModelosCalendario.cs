using System.Globalization;
using System.Text.Json;
using Sigep.Api.Sesiones;
using Sigep.Core;
using Sigep.Core.Calendarios;
using Sigep.Data.Entidades;

namespace Sigep.Api.Calendarios;

public sealed record VacacionDto(string? Inicio, string? Fin);

public sealed record AsuetoDto(string? Fecha, string? Destino);

public sealed record GenerarCalendarioSolicitud(int? DiaSemana, List<VacacionDto>? Vacaciones, bool? Sobrescribir);

public sealed record CalendarioRespuesta(
    int Anio,
    int DiaSemana,
    IReadOnlyList<VacacionDto> Vacaciones,
    IReadOnlyList<AsuetoDto> Asuetos,
    int Version,
    DateTimeOffset ModificadoEn,
    string ModificadoPor);

public sealed record ResumenArchivo(int Sesiones, int Celebradas, int Extraordinarias, int Puntos, int Archivos);

public sealed record GeneracionRespuesta(
    string Id,
    int Anio,
    DateTimeOffset CreadoEn,
    string CreadoPor,
    CalendarioRespuesta? Calendario,
    ResumenArchivo Resumen);

public sealed record CalendarioYSesiones(CalendarioRespuesta Calendario, IReadOnlyList<SesionRespuesta> Sesiones);

public sealed record CalendarioGenerado(
    CalendarioRespuesta Calendario,
    IReadOnlyList<SesionRespuesta> Sesiones,
    GeneracionRespuesta? Generacion);

public static class ModelosCalendario
{
    public static string Json<T>(T valor) => JsonSerializer.Serialize(valor, JsonSerializerOptions.Web);

    public static T DeJson<T>(string texto) => JsonSerializer.Deserialize<T>(texto, JsonSerializerOptions.Web)!;

    public static string Iso(DateOnly fecha) => fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static DateOnly? Fecha(string? texto) =>
        DateOnly.TryParseExact(texto, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var f) ? f : null;

    public static List<VacacionDto> Vacaciones(CalendarioEntidad e) => DeJson<List<VacacionDto>>(e.Vacaciones);

    public static List<AsuetoDto> Asuetos(CalendarioEntidad e) => DeJson<List<AsuetoDto>>(e.Asuetos);

    public static CalendarioRespuesta Respuesta(CalendarioEntidad e) =>
        new(e.Anio, e.DiaSemana, Vacaciones(e), Asuetos(e), e.Version, e.ModificadoEn.ToUniversalTime(), e.ModificadoPor);

    public static GeneracionRespuesta Respuesta(GeneracionEntidad g) => new(
        g.Id, g.Anio, g.CreadoEn.ToUniversalTime(), g.CreadoPor,
        g.Calendario is null ? null : DeJson<CalendarioRespuesta>(g.Calendario),
        DeJson<ResumenArchivo>(g.Resumen));

    public static Calendario ADominio(CalendarioEntidad e) => new(
        e.Anio,
        (DayOfWeek)e.DiaSemana,
        [.. Vacaciones(e).Select(v => new PeriodoVacacional(Fecha(v.Inicio)!.Value, Fecha(v.Fin)!.Value))],
        [.. Asuetos(e).Select(a => new Asueto(Fecha(a.Fecha)!.Value, Fecha(a.Destino)!.Value))]);

    public static IReadOnlyList<PeriodoVacacional> PeriodosValidos(IEnumerable<VacacionDto>? vacaciones) =>
        [.. (vacaciones ?? []).Select(v =>
        {
            var (inicio, fin) = (Fecha(v?.Inicio), Fecha(v?.Fin));
            if (inicio is null || fin is null)
            {
                throw new ReglaException("VALIDACION", "Periodo vacacional con fechas inválidas.");
            }
            return new PeriodoVacacional(inicio.Value, fin.Value);
        })];

    public static Asueto AsuetoValido(AsuetoDto? asueto)
    {
        var (fecha, destino) = (Fecha(asueto?.Fecha), Fecha(asueto?.Destino));
        if (fecha is null || destino is null) throw new ReglaException("VALIDACION", "Asueto con fechas inválidas.");
        return new Asueto(fecha.Value, destino.Value);
    }
}
