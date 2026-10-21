namespace Sigep.Core.Sesiones;

public static class ReglasSesion
{
    public static IReadOnlyList<SesionCalculada> CalcularEstados(IEnumerable<Sesion> sesiones, DateOnly hoy)
    {
        var ordenadas = sesiones.OrderBy(s => s.Fecha).ToList();
        var proxima = ordenadas.FirstOrDefault(s => s.Fecha >= hoy && !s.Celebrada);
        var contadores = new Dictionary<(int Anio, TipoSesion Tipo), int>();
        var resultado = new List<SesionCalculada>(ordenadas.Count);

        foreach (var sesion in ordenadas)
        {
            var estado = sesion.Celebrada ? EstadoSesion.Celebrada
                : sesion.Fecha == proxima?.Fecha ? EstadoSesion.Proxima
                : sesion.Fecha < hoy ? EstadoSesion.NoCelebrada
                : EstadoSesion.Pendiente;

            int? numero = null;
            if (estado != EstadoSesion.NoCelebrada)
            {
                var clave = (sesion.Fecha.Year, sesion.Tipo);
                var siguiente = sesion.NumeroAncla ?? contadores.GetValueOrDefault(clave) + 1;
                contadores[clave] = siguiente;
                numero = siguiente;
            }

            resultado.Add(new SesionCalculada(sesion, estado, numero));
        }

        return resultado;
    }
}
