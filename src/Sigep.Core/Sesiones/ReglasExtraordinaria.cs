using Sigep.Core.Calendarios;

namespace Sigep.Core.Sesiones;

public static class ReglasExtraordinaria
{
    private const int DiasSinOrdinariaSiguiente = 60;

    public static IReadOnlyList<DateOnly> FechasDisponibles(
        IEnumerable<Sesion> sesiones, IEnumerable<Calendario> calendarios, DateOnly hoy)
    {
        var todas = sesiones.ToList();
        var ordinarias = todas.Where(s => s.Tipo == TipoSesion.Ordinaria).Select(s => s.Fecha).Order().ToList();
        DateOnly? anterior = ordinarias.Where(f => f <= hoy).Select(f => (DateOnly?)f).LastOrDefault();
        DateOnly? siguiente = ordinarias.Where(f => f > hoy).Select(f => (DateOnly?)f).FirstOrDefault();

        var inicio = anterior is { } a && a.AddDays(1) > hoy ? a.AddDays(1) : hoy;
        var fin = siguiente?.AddDays(-1) ?? hoy.AddDays(DiasSinOrdinariaSiguiente);
        var ocupadas = todas.Select(s => s.Fecha).ToHashSet();
        var diaSesionPorAnio = calendarios.ToDictionary(c => c.Anio, c => c.DiaSemana);

        var disponibles = new List<DateOnly>();
        for (var f = inicio; f <= fin; f = f.AddDays(1))
        {
            if (f.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) continue;
            if (diaSesionPorAnio.TryGetValue(f.Year, out var dia) && f.DayOfWeek == dia) continue;
            if (ocupadas.Contains(f)) continue;
            disponibles.Add(f);
        }
        return disponibles;
    }
}
