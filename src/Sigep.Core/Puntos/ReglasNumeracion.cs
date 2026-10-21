namespace Sigep.Core.Puntos;

public static class ReglasNumeracion
{
    public static IReadOnlyList<PuntoNumerado> OrdenarPuntosDocumento(IEnumerable<Punto> puntos, IReadOnlyList<string> secciones)
    {
        var posicion = secciones.Select((id, i) => (id, i)).ToDictionary(x => x.id, x => x.i);
        int Rango(Punto p) => posicion.GetValueOrDefault(p.Seccion, secciones.Count);

        return puntos
            .OrderBy(Rango)
            .ThenBy(p => p.Fijo ? 0 : 1)
            .ThenBy(p => p.Orden)
            .ThenBy(p => p.CreadoEn)
            .ThenBy(p => p.Id, StringComparer.Ordinal)
            .Select((p, i) => new PuntoNumerado(p, i + 1))
            .ToList();
    }
}
