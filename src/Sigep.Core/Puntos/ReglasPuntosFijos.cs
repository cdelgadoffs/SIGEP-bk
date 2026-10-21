using Sigep.Core.Catalogos;
using Sigep.Core.Comun;
using Sigep.Core.Sesiones;

namespace Sigep.Core.Puntos;

public static class ReglasPuntosFijos
{
    public const string RequiereSesionAnteriorCelebrada = "sesion-anterior-celebrada";
    private const string ClaveOrdenDia = "orden-dia";
    private const string ClaveActaAnterior = "acta-anterior";
    private const decimal PasoActaAutomatica = 0.001m;

    public static IReadOnlyList<Punto> GenerarPuntosFijos(
        Sesion sesion, IEnumerable<Sesion> sesiones, IReadOnlyList<PuntoFijoCatalogo> catalogo)
    {
        var todas = sesiones.ToList();
        var anterior = todas
            .Where(s => s.Tipo == TipoSesion.Ordinaria && s.Fecha < sesion.Fecha)
            .MaxBy(s => s.Fecha);
        var fechaAnterior = anterior is null ? "" : Fechas.FechaLarga(anterior.Fecha);

        var resultado = catalogo
            .Select((f, i) => (f, i))
            .Where(x => x.f.Tipos is null || x.f.Tipos.Contains(sesion.Tipo))
            .Where(x => CumpleCondicion(x.f.Requiere, anterior))
            .Select(x => Armar(sesion, x.f, x.i, x.f.Id,
                x.f.Texto.Replace("{tipo}", "ordinaria").Replace("{fecha}", fechaAnterior)))
            .ToList();

        if (sesion.Tipo != TipoSesion.Ordinaria) return resultado;

        var indiceActa = IndiceDe(catalogo, ClaveActaAnterior);
        var indiceOrden = IndiceDe(catalogo, ClaveOrdenDia);
        var molde = indiceActa >= 0 ? catalogo[indiceActa] : indiceOrden >= 0 ? catalogo[indiceOrden] : null;
        if (molde is null) return resultado;
        var baseOrden = indiceActa >= 0 ? indiceActa : Math.Max(0, indiceOrden);

        var actas = ActasExtraordinariasPendientes(sesion, todas, anterior);
        for (var k = 0; k < actas.Count; k++)
        {
            var fecha = actas[k];
            resultado.Add(Armar(sesion, molde with { Encabezado = false },
                baseOrden + (k + 1) * PasoActaAutomatica,
                $"acta-auto-{Fechas.Iso(fecha)}",
                $"Aprobación, en su caso, del acta de la sesión extraordinaria del {Fechas.FechaLarga(fecha)}."));
        }

        return resultado;
    }

    private static List<DateOnly> ActasExtraordinariasPendientes(Sesion sesion, List<Sesion> sesiones, Sesion? anterior)
    {
        var fechaAnterior = anterior?.Fecha ?? sesion.Fecha.AddDays(-7);
        return sesiones
            .Where(s => s.Tipo == TipoSesion.Extraordinaria && s.Celebrada)
            .Select(s => s.Fecha)
            .Where(f =>
            {
                if (f.AddDays(1) == sesion.Fecha) return false;
                if (f.AddDays(1) == fechaAnterior) return f < sesion.Fecha;
                return f > fechaAnterior && f < sesion.Fecha;
            })
            .Order()
            .ToList();
    }

    private static bool CumpleCondicion(string? requiere, Sesion? anterior) => requiere switch
    {
        null => true,
        RequiereSesionAnteriorCelebrada => anterior?.Celebrada == true,
        _ => false,
    };

    private static int IndiceDe(IReadOnlyList<PuntoFijoCatalogo> catalogo, string id)
    {
        for (var i = 0; i < catalogo.Count; i++)
        {
            if (catalogo[i].Id == id) return i;
        }
        return -1;
    }

    private static Punto Armar(Sesion sesion, PuntoFijoCatalogo fijo, decimal orden, string clave, string contenido) => new(
        Id: $"fijo:{Fechas.Iso(sesion.Fecha)}:{clave}",
        Seccion: fijo.Seccion,
        Orden: orden,
        Contenido: contenido,
        Remitente: fijo.Remitente,
        Fijo: true,
        Clave: clave,
        Encabezado: fijo.Encabezado,
        Tratado: sesion.FijosTratados?.GetValueOrDefault(clave, true) ?? true,
        TextoVotacion: fijo.TextoVoto);
}
