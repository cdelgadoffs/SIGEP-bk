using Sigep.Core.Sesiones;
using Sigep.Core.Votaciones;
using static Sigep.Core.Tests.Votaciones.Datos;

namespace Sigep.Core.Tests.Votaciones;

public class ReglasEngroseTests
{
    private static readonly DateOnly Fecha = new(2026, 10, 14);

    private static Engrose? Generar(VotacionEntrada? votacion = null, bool fijo = false, bool confidencial = false,
        TipoSesion tipo = TipoSesion.Ordinaria, bool conFirmantes = true) =>
        ReglasEngrose.EngroseDePunto(
            new DatosEngrose(fijo, confidencial, votacion, Fecha, tipo, conFirmantes ? Ana : null, conFirmantes ? "Marta Ruiz" : null),
            CatalogoVotacion, TextoDeEngrose);

    [Fact]
    public void ArmaElParrafoConVotacionTipoYFechaEnLetras()
    {
        Assert.Equal(
            "Así lo aprobaron por unanimidad de votos las personas integrantes del Pleno, en sesión ordinaria de catorce de octubre de dos mil veintiséis.",
            Generar()!.Parrafo);
    }

    [Fact]
    public void LasFirmasVanEnMayusculasSinArticulo()
    {
        var engrose = Generar()!;

        Assert.Equal(new Firma("MAESTRA ANA PÉREZ", "PRESIDENTE", "DEL ÓRGANO"), engrose.FirmaPresidente);
        Assert.Equal(new Firma("MARTA RUIZ", "SECRETARIO EJECUTIVO", "DEL PLENO"), engrose.FirmaSecretario);
    }

    [Fact]
    public void SinFirmantesQuedanMarcasPendientes()
    {
        var engrose = Generar(conFirmantes: false)!;

        Assert.Equal("<<presidente>>", engrose.FirmaPresidente.Nombre);
        Assert.Equal("<<secretario>>", engrose.FirmaSecretario.Nombre);
    }

    [Fact]
    public void LosFijosYLosConfidencialesNoLlevanEngrose()
    {
        Assert.Null(Generar(fijo: true));
        Assert.Null(Generar(confidencial: true));
    }

    [Theory]
    [InlineData("mayoria-4", null, "por mayoría de cuatro votos, con el voto en contra de el licenciado Luis Gómez,")]
    [InlineData("retirar", null, "por decisión de retirar el asunto,")]
    [InlineData("unanimidad", "concurrente", "por unanimidad de votos, en votación concurrente,")]
    [InlineData("inexistente", null, "por unanimidad de votos")]
    public void ElDescriptorDependeDeLaVotacion(string voto, string? votacion, string descriptor)
    {
        string[]? quorum = voto == "mayoria-4" ? ["i2"] : null;

        var parrafo = Generar(new VotacionEntrada(Voto: voto, Votacion: votacion, Quorum: quorum))!.Parrafo;

        Assert.StartsWith($"Así lo aprobaron {descriptor} las personas", parrafo);
    }

    [Fact]
    public void LaExtraordinariaLoDiceEnElParrafo()
    {
        Assert.Contains("en sesión extraordinaria de", Generar(tipo: TipoSesion.Extraordinaria)!.Parrafo);
    }
}
