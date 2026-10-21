using Sigep.Core.Votaciones;
using static Sigep.Core.Tests.Votaciones.Datos;

namespace Sigep.Core.Tests.Votaciones;

public class ReglasVotacionTests
{
    private static IReadOnlyList<LineaAcuerdo> Lineas(params string[] parrafos) => ReglasVotacion.LineasDeAcuerdo(parrafos);

    [Theory]
    [InlineData(0, 1, false, "ÚNICO")]
    [InlineData(0, 1, true, "PRIMERO")]
    [InlineData(0, 3, false, "PRIMERO")]
    [InlineData(6, 7, false, "SÉPTIMO")]
    [InlineData(9, 12, false, "DÉCIMO")]
    [InlineData(10, 12, false, "DÉCIMO PRIMERO")]
    [InlineData(18, 19, false, "DÉCIMO NOVENO")]
    public void PrefijoOrdinal(int indice, int total, bool sinUnico, string esperado)
    {
        Assert.Equal(esperado, ReglasVotacion.PrefijoOrdinal(indice, total, sinUnico));
    }

    [Fact]
    public void ElOrdinalVeinteSeRechazaEnVezDeEscribirloMal()
    {
        var error = Assert.Throws<ReglaException>(() => ReglasVotacion.PrefijoOrdinal(19, 20));
        Assert.Equal("VALIDACION", error.Codigo);
    }

    [Fact]
    public void LasLineasQuitanElPrefijoEscritoAManoYOmitenLasVacias()
    {
        var lineas = Lineas("PRIMERO. Se aprueba.", "   ", "**Segundo.** Se instruye.\ncon detalle");

        Assert.Equal([new LineaAcuerdo("PRIMERO", "Se aprueba."), new LineaAcuerdo("SEGUNDO", "Se instruye. con detalle")], lineas);
    }

    [Fact]
    public void UnAcuerdoDeMasDeDiecinueveItemsSeRechaza()
    {
        Assert.Throws<ReglaException>(() => Lineas([.. Enumerable.Range(1, 20).Select(i => $"Ítem {i}")]));
    }

    [Fact]
    public void ValidarVotacionRellenaConLaPrimeraOpcionDeCadaCatalogo()
    {
        var v = ReglasVotacion.ValidarVotacion(new VotacionEntrada(), CatalogoVotacion);

        Assert.Equal(("unanimidad", "economica", "aprueba"), (v.Voto, v.Votacion, v.Estado));
        Assert.Empty(v.Quorum);
        Assert.Equal("", v.Precision);
    }

    [Theory]
    [InlineData("inexistente", null)]
    [InlineData("unanimidad", new[] { "i1" })]
    [InlineData("mayoria-3", new[] { "i1", "i1" })]
    [InlineData("mayoria-4", new[] { "fantasma" })]
    public void ValidarVotacionRechazaVotoOQuorumInvalidos(string voto, string[]? quorum)
    {
        Assert.Throws<ReglaException>(() =>
            ReglasVotacion.ValidarVotacion(new VotacionEntrada(Voto: voto, Quorum: quorum), CatalogoVotacion));
    }

    [Fact]
    public void LaPrecisionSoloSeConservaSiVotoYVotacionLaAdmiten()
    {
        var economica = ReglasVotacion.ValidarVotacion(new VotacionEntrada(Precision: "x"), CatalogoVotacion);
        var concurrente = ReglasVotacion.ValidarVotacion(new VotacionEntrada(Votacion: "concurrente", Precision: "x"), CatalogoVotacion);

        Assert.Equal("", economica.Precision);
        Assert.Equal("x", concurrente.Precision);
    }

    [Fact]
    public void UnTextoManualDemasiadoLargoSeRechaza()
    {
        Assert.Throws<ReglaException>(() =>
            ReglasVotacion.ValidarVotacion(new VotacionEntrada(TextoManual: new string('a', 20001)), CatalogoVotacion));
    }

    [Fact]
    public void TextoPorOmision()
    {
        Assert.Equal("El Pleno, en votación económica, por unanimidad, aprueba.",
            ReglasVotacion.TextoVotacion(null, [], CatalogoVotacion));
    }

    [Fact]
    public void ElAcuerdoUnicoSeFusionaAlFinal()
    {
        Assert.Equal("El Pleno, en votación económica, por unanimidad, aprueba, se aprueba el proyecto.",
            ReglasVotacion.TextoVotacion(null, Lineas("Se aprueba el proyecto."), CatalogoVotacion));
    }

    [Fact]
    public void MayoriaSinQuorumConVariasLineasTerminaEnDosPuntos()
    {
        Assert.Equal("El Pleno, por mayoría de cuatro votos, con el voto en contra de <<pendiente>>, aprueba:",
            ReglasVotacion.TextoVotacion(new VotacionEntrada(Voto: "mayoria-4"), Lineas("Uno.", "Dos."), CatalogoVotacion));
    }

    [Fact]
    public void MayoriaNombraALosQueVotaronEnContra()
    {
        var texto = ReglasVotacion.TextoVotacion(
            new VotacionEntrada(Voto: "mayoria-3", Quorum: ["i1", "i2"]), Lineas("Se aprueba."), CatalogoVotacion);

        Assert.Equal(
            "El Pleno, por mayoría de tres votos, con el voto en contra de la maestra Ana Pérez y el licenciado Luis Gómez, aprueba se aprueba.",
            texto);
    }

    [Fact]
    public void RetirarYPrecision()
    {
        Assert.Equal("El Pleno, acuerda retirar.",
            ReglasVotacion.TextoVotacion(new VotacionEntrada(Voto: "retirar"), [], CatalogoVotacion));
        Assert.Equal("El Pleno, por unanimidad de votos, con la precisión de que x, aprueba.",
            ReglasVotacion.TextoVotacion(new VotacionEntrada(Votacion: "concurrente", Precision: "x"), [], CatalogoVotacion));
    }

    [Fact]
    public void ElTextoManualSustituyeAlGeneradoYUnaVotacionDanadaDaTextoVacio()
    {
        Assert.Equal("Texto propio.",
            ReglasVotacion.TextoDePunto(new VotacionEntrada(Voto: "inexistente", TextoManual: "Texto propio."), false, [], CatalogoVotacion));
        Assert.Equal("",
            ReglasVotacion.TextoDePunto(new VotacionEntrada(Voto: "inexistente"), false, [], CatalogoVotacion));
    }

    [Fact]
    public void TextosDeInforme()
    {
        Assert.Equal("El Pleno toma conocimiento del informe presentado.",
            ReglasVotacion.TextoInforme(null, CatalogoVotacion));
        Assert.Equal("El Pleno toma conocimiento de el avance.",
            ReglasVotacion.TextoInforme(new VotacionEntrada(Conocimiento: "extendido", Complemento: " el avance "), CatalogoVotacion));
        Assert.Equal("",
            ReglasVotacion.TextoInforme(new VotacionEntrada(Conocimiento: "extendido"), CatalogoVotacion));
    }
}
