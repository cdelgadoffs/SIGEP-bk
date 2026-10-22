using Sigep.Core.Sesiones;

namespace Sigep.Core.Calendarios;

public static class ReglasCalendario
{
    public static bool EnVacaciones(IEnumerable<PeriodoVacacional> vacaciones, DateOnly fecha) =>
        vacaciones.Any(v => v.Contiene(fecha));

    public static void ValidarCalendario(Calendario calendario)
    {
        ValidarAnio(calendario.Anio);
        if (calendario.DiaSemana is < DayOfWeek.Monday or > DayOfWeek.Friday)
        {
            throw new ReglaException("VALIDACION", "El día de sesión debe ser de lunes a viernes.");
        }
        if (calendario.Vacaciones.Any(v => v.Inicio > v.Fin))
        {
            throw new ReglaException("VALIDACION", "El inicio de las vacaciones debe ser anterior a su fin.");
        }
    }

    public static void ValidarAsueto(Calendario calendario, Asueto asueto)
    {
        ValidarAnio(calendario.Anio);
        var (fecha, destino) = (asueto.Fecha, asueto.Destino);
        if (fecha.Year != calendario.Anio)
        {
            throw new ReglaException("VALIDACION", $"El asueto del {Iso(fecha)} no es del año {calendario.Anio}.");
        }
        if (fecha.DayOfWeek != calendario.DiaSemana)
        {
            throw new ReglaException("VALIDACION", $"El {Iso(fecha)} no es día de sesión ordinaria; no requiere reprogramación.");
        }
        if (destino != fecha.AddDays(-1) && destino != fecha.AddDays(1))
        {
            throw new ReglaException("VALIDACION", "Un asueto solo puede reprogramarse al día anterior o al siguiente.");
        }
        if (EnVacaciones(calendario.Vacaciones, destino))
        {
            throw new ReglaException("VALIDACION", "El día de destino cae en un periodo vacacional.");
        }
        if (calendario.Asuetos.Any(a => a.Fecha == fecha))
        {
            throw new ReglaException("VALIDACION", $"Ya existe un asueto registrado el {Iso(fecha)}.");
        }
    }

    public static void ValidarOrigenAsueto(Sesion? origen, DateOnly fecha, bool tienePuntos)
    {
        if (origen is null)
        {
            throw new ReglaException("VALIDACION", $"No hay una sesión programada el {Iso(fecha)}.");
        }
        if (origen.Tipo != TipoSesion.Ordinaria)
        {
            throw new ReglaException("VALIDACION", "Las sesiones extraordinarias no se reprograman con asuetos.");
        }
        ExigirReprogramable(origen, tienePuntos, $"La sesión del {Iso(fecha)} ya tiene puntos; no se puede reprogramar.");
    }

    public static void ValidarDestinoAsueto(Sesion? destino)
    {
        if (destino is not null && destino.Tipo != TipoSesion.Ordinaria)
        {
            throw new ReglaException("VALIDACION", $"El {Iso(destino.Fecha)} ya tiene una sesión extraordinaria; elige otro día.");
        }
    }

    public static void ValidarRetornoAsueto(Sesion? destino, Asueto asueto, bool tienePuntos)
    {
        if (destino is null) return;
        ExigirReprogramable(destino, tienePuntos,
            $"La sesión del {Iso(asueto.Destino)} ya tiene puntos; no se puede devolver al {Iso(asueto.Fecha)}.");
        if (destino.Tipo != TipoSesion.Ordinaria)
        {
            throw new ReglaException("VALIDACION",
                $"La sesión del {Iso(asueto.Destino)} es extraordinaria; no se puede devolver al {Iso(asueto.Fecha)}.");
        }
    }

    private static void ExigirReprogramable(Sesion sesion, bool tienePuntos, string mensajePuntos)
    {
        if (sesion.Celebrada)
        {
            throw new ReglaException("SESION_CELEBRADA", $"La sesión del {Iso(sesion.Fecha)} ya fue celebrada y no se puede reprogramar.");
        }
        if (tienePuntos) throw new ReglaException("VALIDACION", mensajePuntos);
    }

    public static IReadOnlyList<DateOnly> GenerarFechasAnuales(Calendario calendario)
    {
        var diferencia = ((int)calendario.DiaSemana - (int)new DateOnly(calendario.Anio, 1, 1).DayOfWeek + 7) % 7;
        var fechas = new SortedSet<DateOnly>();

        for (var f = new DateOnly(calendario.Anio, 1, 1).AddDays(diferencia); f.Year == calendario.Anio; f = f.AddDays(7))
        {
            if (EnVacaciones(calendario.Vacaciones, f)) continue;
            var destino = calendario.Asuetos.FirstOrDefault(a => a.Fecha == f)?.Destino ?? f;
            if (!EnVacaciones(calendario.Vacaciones, destino)) fechas.Add(destino);
        }

        return [.. fechas];
    }

    public static void ValidarAnio(int anio)
    {
        if (anio is < 2000 or > 2100)
        {
            throw new ReglaException("VALIDACION", "El año del calendario es inválido.");
        }
    }

    private static string Iso(DateOnly fecha) => Comun.Fechas.Iso(fecha);
}
