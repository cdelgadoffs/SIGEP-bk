using Sigep.Core.Calendarios;
using Sigep.Core.Sesiones;

namespace Sigep.Core.Tests.Calendarios;

public class ReglasAsuetoSesionTests
{
    private static readonly DateOnly Fecha = new(2026, 11, 4);
    private static readonly Asueto Asueto = new(Fecha, Fecha.AddDays(1));

    private static ReglaException Falla(Action accion) => Assert.Throws<ReglaException>(accion);

    [Fact]
    public void OrigenSinSesionSeRechaza()
    {
        var error = Falla(() => ReglasCalendario.ValidarOrigenAsueto(null, Fecha, false));
        Assert.Equal("VALIDACION", error.Codigo);
        Assert.Contains("2026-11-04", error.Message);
    }

    [Fact]
    public void OrigenOrdinariaLibreSeAcepta() =>
        ReglasCalendario.ValidarOrigenAsueto(new Sesion(Fecha), Fecha, false);

    [Fact]
    public void OrigenCelebradaSeRechazaConSesionCelebrada() =>
        Assert.Equal("SESION_CELEBRADA",
            Falla(() => ReglasCalendario.ValidarOrigenAsueto(new Sesion(Fecha, Celebrada: true), Fecha, false)).Codigo);

    [Fact]
    public void OrigenConPuntosSeRechaza() =>
        Assert.Contains("ya tiene puntos",
            Falla(() => ReglasCalendario.ValidarOrigenAsueto(new Sesion(Fecha), Fecha, true)).Message);

    [Fact]
    public void OrigenExtraordinariaSeRechaza() =>
        Assert.Contains("extraordinarias",
            Falla(() => ReglasCalendario.ValidarOrigenAsueto(new Sesion(Fecha, TipoSesion.Extraordinaria), Fecha, false)).Message);

    [Fact]
    public void DestinoVacioUOrdinarioSeAcepta()
    {
        ReglasCalendario.ValidarDestinoAsueto(null);
        ReglasCalendario.ValidarDestinoAsueto(new Sesion(Asueto.Destino));
    }

    [Fact]
    public void DestinoExtraordinarioSeRechaza() =>
        Assert.Equal("VALIDACION",
            Falla(() => ReglasCalendario.ValidarDestinoAsueto(new Sesion(Asueto.Destino, TipoSesion.Extraordinaria))).Codigo);

    [Fact]
    public void RetornoSinSesionEnDestinoSeAcepta() =>
        ReglasCalendario.ValidarRetornoAsueto(null, Asueto, true);

    [Fact]
    public void RetornoConDestinoCelebradoSeRechaza() =>
        Assert.Equal("SESION_CELEBRADA",
            Falla(() => ReglasCalendario.ValidarRetornoAsueto(new Sesion(Asueto.Destino, Celebrada: true), Asueto, false)).Codigo);

    [Fact]
    public void RetornoConPuntosEnDestinoSeRechaza() =>
        Assert.Contains("no se puede devolver al 2026-11-04",
            Falla(() => ReglasCalendario.ValidarRetornoAsueto(new Sesion(Asueto.Destino), Asueto, true)).Message);

    [Fact]
    public void RetornoConDestinoExtraordinarioSeRechaza() =>
        Assert.Contains("es extraordinaria",
            Falla(() => ReglasCalendario.ValidarRetornoAsueto(new Sesion(Asueto.Destino, TipoSesion.Extraordinaria), Asueto, false)).Message);
}
