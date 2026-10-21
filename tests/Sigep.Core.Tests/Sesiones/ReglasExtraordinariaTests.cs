using Sigep.Core.Calendarios;
using Sigep.Core.Sesiones;

namespace Sigep.Core.Tests.Sesiones;

public class ReglasExtraordinariaTests
{
    private static DateOnly F(string iso) => DateOnly.Parse(iso);

    private static readonly Calendario[] Calendarios = [new(2026, DayOfWeek.Wednesday, [], [])];

    private static readonly Sesion[] Ordinarias =
        [new(F("2026-10-07"), Celebrada: true), new(F("2026-10-14")), new(F("2026-10-21"))];

    [Fact]
    public void ElDiaDeUnaOrdinariaEmpiezaMananaYTerminaAntesDeLaSiguiente()
    {
        var fechas = ReglasExtraordinaria.FechasDisponibles(Ordinarias, Calendarios, F("2026-10-14"));

        Assert.Equal([F("2026-10-15"), F("2026-10-16"), F("2026-10-19"), F("2026-10-20")], fechas);
    }

    [Fact]
    public void UnDiaSinOrdinariaEmpiezaHoy()
    {
        var fechas = ReglasExtraordinaria.FechasDisponibles(Ordinarias, Calendarios, F("2026-10-16"));

        Assert.Equal([F("2026-10-16"), F("2026-10-19"), F("2026-10-20")], fechas);
    }

    [Fact]
    public void OmiteLasFechasQueYaTienenSesion()
    {
        Sesion[] sesiones = [.. Ordinarias, new(F("2026-10-16"), TipoSesion.Extraordinaria)];

        var fechas = ReglasExtraordinaria.FechasDisponibles(sesiones, Calendarios, F("2026-10-14"));

        Assert.DoesNotContain(F("2026-10-16"), fechas);
    }

    [Fact]
    public void SinOrdinariaSiguienteLlegaASesentaDiasSinFinesDeSemanaNiDiaDeSesion()
    {
        var fechas = ReglasExtraordinaria.FechasDisponibles([new Sesion(F("2026-10-07"))], Calendarios, F("2026-10-14"));

        Assert.Equal(F("2026-10-15"), fechas[0]);
        Assert.Equal(F("2026-12-11"), fechas[^1]);
        Assert.DoesNotContain(fechas, f => f.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday);
        Assert.DoesNotContain(F("2026-10-21"), fechas);
    }

    [Fact]
    public void SinCalendarioDelAnioElDiaDeSesionQuedaDisponible()
    {
        var fechas = ReglasExtraordinaria.FechasDisponibles([new Sesion(F("2026-10-07"))], [], F("2026-10-19"));

        Assert.Contains(F("2026-10-21"), fechas);
    }
}
