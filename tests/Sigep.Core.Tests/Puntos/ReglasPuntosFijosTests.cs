using Sigep.Core.Catalogos;
using Sigep.Core.Puntos;
using Sigep.Core.Sesiones;

namespace Sigep.Core.Tests.Puntos;

public class ReglasPuntosFijosTests
{
    private static DateOnly F(string iso) => DateOnly.Parse(iso);

    private static readonly PuntoFijoCatalogo[] Catalogo =
    [
        new("orden-dia", "actas", "pleno", "Aprobación, en su caso, del orden del día.",
            [TipoSesion.Ordinaria, TipoSesion.Extraordinaria], TextoVoto: "Aprueba el orden del día."),
        new("acta-anterior", "actas", "pleno", "Aprobación, en su caso, del acta de la sesión {tipo} del {fecha}.",
            [TipoSesion.Ordinaria], Requiere: "sesion-anterior-celebrada", TextoVoto: "Aprueba el acta."),
        new("asuntos-generales", "asuntos-generales", "pleno", "Asuntos generales.",
            [TipoSesion.Ordinaria], Encabezado: true),
    ];

    private static readonly Sesion Anterior = new(F("2026-10-07"), Celebrada: true);
    private static readonly Sesion Actual = new(F("2026-10-14"));

    private static IReadOnlyList<Punto> Generar(Sesion sesion, params Sesion[] otras) =>
        ReglasPuntosFijos.GenerarPuntosFijos(sesion, [sesion, .. otras], Catalogo);

    [Fact]
    public void OrdinariaConLaAnteriorCelebradaTraeLosTres()
    {
        var fijos = Generar(Actual, Anterior);

        Assert.Equal(["orden-dia", "acta-anterior", "asuntos-generales"], fijos.Select(p => p.Clave));
        Assert.All(fijos, p => Assert.True(p.Fijo));
        Assert.Equal("fijo:2026-10-14:orden-dia", fijos[0].Id);
    }

    [Fact]
    public void ElActaAnteriorNombraLaFechaLargaDeLaOrdinariaAnterior()
    {
        var acta = Generar(Actual, Anterior).Single(p => p.Clave == "acta-anterior");

        Assert.Equal("Aprobación, en su caso, del acta de la sesión ordinaria del 7 de octubre de 2026.", acta.Contenido);
        Assert.Equal("Aprueba el acta.", acta.TextoVotacion);
    }

    [Fact]
    public void SinLaAnteriorCelebradaNoHayActaAnterior()
    {
        var fijos = Generar(Actual, Anterior with { Celebrada = false });

        Assert.DoesNotContain(fijos, p => p.Clave == "acta-anterior");
    }

    [Fact]
    public void LaExtraordinariaSoloTraeElOrdenDelDia()
    {
        var extra = new Sesion(F("2026-10-09"), TipoSesion.Extraordinaria);

        var fijos = Generar(extra, Anterior);

        Assert.Equal(["orden-dia"], fijos.Select(p => p.Clave));
    }

    [Fact]
    public void AsuntosGeneralesEsUnEncabezado()
    {
        var ag = Generar(Actual, Anterior).Single(p => p.Clave == "asuntos-generales");

        Assert.True(ag.Encabezado);
        Assert.Equal("asuntos-generales", ag.Seccion);
    }

    [Fact]
    public void LasActasDeExtraordinariasSiguenLaReglaDeFechas()
    {
        var fijos = Generar(
            Actual,
            Anterior,
            new Sesion(F("2026-10-06"), TipoSesion.Extraordinaria, Celebrada: true),
            new Sesion(F("2026-10-09"), TipoSesion.Extraordinaria, Celebrada: true),
            new Sesion(F("2026-10-13"), TipoSesion.Extraordinaria, Celebrada: true),
            new Sesion(F("2026-10-12"), TipoSesion.Extraordinaria));

        Assert.Equal(
            ["orden-dia", "acta-anterior", "acta-auto-2026-10-06", "acta-auto-2026-10-09", "asuntos-generales"],
            fijos.OrderBy(p => p.Orden).Select(p => p.Clave));
        Assert.Equal(
            "Aprobación, en su caso, del acta de la sesión extraordinaria del 9 de octubre de 2026.",
            fijos.Single(p => p.Clave == "acta-auto-2026-10-09").Contenido);
    }

    [Fact]
    public void LaExtraordinariaDelDiaAnteriorNoVaEnEsaOrdinaria()
    {
        var fijos = Generar(Anterior, new Sesion(F("2026-10-06"), TipoSesion.Extraordinaria, Celebrada: true));

        Assert.DoesNotContain(fijos, p => p.Clave == "acta-auto-2026-10-06");
    }

    [Fact]
    public void LaMarcaDeTratadoSaleDeLaSesionYPorOmisionEsVerdadera()
    {
        var sesion = Actual with { FijosTratados = new Dictionary<string, bool> { ["orden-dia"] = false } };

        var fijos = Generar(sesion, Anterior);

        Assert.False(fijos.Single(p => p.Clave == "orden-dia").Tratado);
        Assert.True(fijos.Single(p => p.Clave == "acta-anterior").Tratado);
    }
}
