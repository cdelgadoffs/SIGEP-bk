namespace Sigep.Core.Calendarios;

public sealed record PeriodoVacacional(DateOnly Inicio, DateOnly Fin)
{
    public bool Contiene(DateOnly fecha) => fecha >= Inicio && fecha <= Fin;
}

public sealed record Asueto(DateOnly Fecha, DateOnly Destino);

public sealed record Calendario(
    int Anio,
    DayOfWeek DiaSemana,
    IReadOnlyList<PeriodoVacacional> Vacaciones,
    IReadOnlyList<Asueto> Asuetos);
