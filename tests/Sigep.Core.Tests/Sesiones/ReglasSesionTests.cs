using Sigep.Core.Sesiones;

namespace Sigep.Core.Tests.Sesiones;

public class ReglasSesionTests
{
    private static readonly DateOnly Hoy = new(2026, 10, 14);

    private static DateOnly F(string iso) => DateOnly.Parse(iso);

    private static SesionCalculada De(IReadOnlyList<SesionCalculada> lista, string iso) =>
        lista.Single(s => s.Sesion.Fecha == F(iso));

    [Fact]
    public void LaProximaEsLaPrimeraFechaDesdeHoySinCelebrar()
    {
        var r = ReglasSesion.CalcularEstados(
            [new(F("2026-10-07"), Celebrada: true), new(F("2026-10-14")), new(F("2026-10-21"))], Hoy);

        Assert.Equal(EstadoSesion.Celebrada, De(r, "2026-10-07").Estado);
        Assert.Equal(EstadoSesion.Proxima, De(r, "2026-10-14").Estado);
        Assert.Equal(EstadoSesion.Pendiente, De(r, "2026-10-21").Estado);
    }

    [Fact]
    public void UnaPasadaSinCelebrarNoConsumeNumero()
    {
        var r = ReglasSesion.CalcularEstados(
            [new(F("2026-09-30"), Celebrada: true), new(F("2026-10-07")), new(F("2026-10-14"))], Hoy);

        Assert.Equal(EstadoSesion.NoCelebrada, De(r, "2026-10-07").Estado);
        Assert.Null(De(r, "2026-10-07").NumeroSesion);
        Assert.Equal(2, De(r, "2026-10-14").NumeroSesion);
    }

    [Fact]
    public void LaNumeracionReiniciaCadaAnio()
    {
        var r = ReglasSesion.CalcularEstados(
            [new(F("2026-12-30")), new(F("2027-01-06")), new(F("2027-01-13"))], Hoy);

        Assert.Equal(1, De(r, "2026-12-30").NumeroSesion);
        Assert.Equal(1, De(r, "2027-01-06").NumeroSesion);
        Assert.Equal(2, De(r, "2027-01-13").NumeroSesion);
    }

    [Fact]
    public void OrdinariasYExtraordinariasLlevanCuentasSeparadas()
    {
        var r = ReglasSesion.CalcularEstados(
            [
                new(F("2026-10-14")),
                new(F("2026-10-16"), TipoSesion.Extraordinaria),
                new(F("2026-10-21")),
            ], Hoy);

        Assert.Equal(1, De(r, "2026-10-14").NumeroSesion);
        Assert.Equal(1, De(r, "2026-10-16").NumeroSesion);
        Assert.Equal(2, De(r, "2026-10-21").NumeroSesion);
    }

    [Fact]
    public void ElAnclaFijaElNumeroYLasPosterioresContinuan()
    {
        var r = ReglasSesion.CalcularEstados(
            [new(F("2026-10-14")), new(F("2026-10-21"), NumeroAncla: 40), new(F("2026-10-28"))], Hoy);

        Assert.Equal(1, De(r, "2026-10-14").NumeroSesion);
        Assert.Equal(40, De(r, "2026-10-21").NumeroSesion);
        Assert.Equal(41, De(r, "2026-10-28").NumeroSesion);
    }

    [Fact]
    public void SalenOrdenadasPorFecha()
    {
        var r = ReglasSesion.CalcularEstados(
            [new(F("2026-10-28")), new(F("2026-10-14")), new(F("2026-10-21"))], Hoy);

        Assert.Equal([F("2026-10-14"), F("2026-10-21"), F("2026-10-28")], r.Select(s => s.Sesion.Fecha));
    }

    [Fact]
    public void SinSesionesFuturasNoHayProxima()
    {
        var r = ReglasSesion.CalcularEstados([new(F("2026-10-07"))], Hoy);

        Assert.DoesNotContain(r, s => s.Estado == EstadoSesion.Proxima);
    }
}
