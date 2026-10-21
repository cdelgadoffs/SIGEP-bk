using Sigep.Core.Calendarios;

namespace Sigep.Core.Tests.Calendarios;

public class ReglasCalendarioTests
{
    private static DateOnly F(string iso) => DateOnly.Parse(iso);

    private static Calendario Miercoles2026(PeriodoVacacional[]? vacaciones = null, Asueto[]? asuetos = null) =>
        new(2026, DayOfWeek.Wednesday, vacaciones ?? [], asuetos ?? []);

    [Fact]
    public void ArrancaEnElPrimerDiaDeSesionDelAnioYSigueCadaSieteDias()
    {
        var fechas = ReglasCalendario.GenerarFechasAnuales(Miercoles2026());

        Assert.Equal(F("2026-01-07"), fechas[0]);
        Assert.Equal(F("2026-01-14"), fechas[1]);
        Assert.Equal(F("2026-12-30"), fechas[^1]);
        Assert.Equal(52, fechas.Count);
    }

    [Fact]
    public void SiElAnioEmpiezaEnElDiaDeSesionEsaEsLaPrimera()
    {
        var fechas = ReglasCalendario.GenerarFechasAnuales(new Calendario(2026, DayOfWeek.Thursday, [], []));

        Assert.Equal(F("2026-01-01"), fechas[0]);
    }

    [Fact]
    public void OmiteLasFechasEnVacaciones()
    {
        var fechas = ReglasCalendario.GenerarFechasAnuales(
            Miercoles2026([new(F("2026-07-13"), F("2026-07-31"))]));

        Assert.DoesNotContain(F("2026-07-15"), fechas);
        Assert.DoesNotContain(F("2026-07-29"), fechas);
        Assert.Contains(F("2026-07-08"), fechas);
        Assert.Contains(F("2026-08-05"), fechas);
    }

    [Fact]
    public void UnAsuetoMueveLaFechaASuDestino()
    {
        var fechas = ReglasCalendario.GenerarFechasAnuales(
            Miercoles2026(asuetos: [new(F("2026-10-14"), F("2026-10-15"))]));

        Assert.DoesNotContain(F("2026-10-14"), fechas);
        Assert.Contains(F("2026-10-15"), fechas);
    }

    [Fact]
    public void UnAsuetoConDestinoEnVacacionesSeOmite()
    {
        var fechas = ReglasCalendario.GenerarFechasAnuales(
            Miercoles2026([new(F("2026-07-16"), F("2026-07-31"))], [new(F("2026-07-15"), F("2026-07-16"))]));

        Assert.DoesNotContain(F("2026-07-15"), fechas);
        Assert.DoesNotContain(F("2026-07-16"), fechas);
    }

    [Fact]
    public void ValidarCalendarioRechazaFinDeSemana()
    {
        var error = Assert.Throws<ReglaException>(() =>
            ReglasCalendario.ValidarCalendario(new Calendario(2026, DayOfWeek.Saturday, [], [])));

        Assert.Equal("VALIDACION", error.Codigo);
    }

    [Fact]
    public void ValidarCalendarioRechazaVacacionesInvertidas()
    {
        Assert.Throws<ReglaException>(() =>
            ReglasCalendario.ValidarCalendario(Miercoles2026([new(F("2026-07-31"), F("2026-07-13"))])));
    }

    [Fact]
    public void ValidarCalendarioRechazaUnAnioFueraDeRango()
    {
        Assert.Throws<ReglaException>(() =>
            ReglasCalendario.ValidarCalendario(new Calendario(1999, DayOfWeek.Wednesday, [], [])));
    }

    [Fact]
    public void ValidarAsuetoAceptaElDiaAnteriorOSiguiente()
    {
        ReglasCalendario.ValidarAsueto(Miercoles2026(), new(F("2026-10-14"), F("2026-10-13")));
        ReglasCalendario.ValidarAsueto(Miercoles2026(), new(F("2026-10-14"), F("2026-10-15")));
    }

    [Theory]
    [InlineData("2026-10-15", "2026-10-16")]
    [InlineData("2026-10-14", "2026-10-16")]
    [InlineData("2027-01-06", "2027-01-07")]
    public void ValidarAsuetoRechazaFechasQueNoCorresponden(string fecha, string destino)
    {
        Assert.Throws<ReglaException>(() =>
            ReglasCalendario.ValidarAsueto(Miercoles2026(), new(F(fecha), F(destino))));
    }

    [Fact]
    public void ValidarAsuetoRechazaDestinoEnVacaciones()
    {
        Assert.Throws<ReglaException>(() =>
            ReglasCalendario.ValidarAsueto(
                Miercoles2026([new(F("2026-10-15"), F("2026-10-20"))]), new(F("2026-10-14"), F("2026-10-15"))));
    }

    [Fact]
    public void ValidarAsuetoRechazaUnAsuetoRepetido()
    {
        var calendario = Miercoles2026(asuetos: [new(F("2026-10-14"), F("2026-10-15"))]);

        Assert.Throws<ReglaException>(() =>
            ReglasCalendario.ValidarAsueto(calendario, new(F("2026-10-14"), F("2026-10-13"))));
    }
}
