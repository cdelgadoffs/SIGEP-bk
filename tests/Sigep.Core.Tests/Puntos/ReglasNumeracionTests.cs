using Sigep.Core.Puntos;

namespace Sigep.Core.Tests.Puntos;

public class ReglasNumeracionTests
{
    private static readonly string[] Secciones = ["actas", "proyectos", "asuntos-generales"];

    private static IReadOnlyList<string> Ids(IEnumerable<Punto> puntos) =>
        ReglasNumeracion.OrdenarPuntosDocumento(puntos, Secciones).Select(p => p.Punto.Id).ToList();

    [Fact]
    public void SigueElOrdenDeLasSeccionesDelCatalogo()
    {
        Assert.Equal(["a", "p", "g"], Ids([new("g", "asuntos-generales", 1), new("p", "proyectos", 1), new("a", "actas", 1)]));
    }

    [Fact]
    public void EnCadaSeccionVanPrimeroLosFijos()
    {
        Assert.Equal(["fijo", "admin"], Ids([new("admin", "actas", 0), new("fijo", "actas", 5, Fijo: true)]));
    }

    [Fact]
    public void LosEmpatesSeResuelvenPorOrdenLuegoCreacionLuegoId()
    {
        var antes = new DateTimeOffset(2026, 10, 1, 9, 0, 0, TimeSpan.Zero);
        var despues = antes.AddHours(1);

        Assert.Equal(
            ["uno", "dos", "tres-a", "tres-b"],
            Ids([
                new("tres-b", "proyectos", 3, CreadoEn: despues),
                new("dos", "proyectos", 2),
                new("tres-a", "proyectos", 3, CreadoEn: antes),
                new("uno", "proyectos", 1),
            ]));
    }

    [Fact]
    public void LasSeccionesDesconocidasVanAlFinal()
    {
        Assert.Equal(["a", "x"], Ids([new("x", "otra", 1), new("a", "asuntos-generales", 9)]));
    }

    [Fact]
    public void NumeraDesdeUnoContandoTodo()
    {
        var numerados = ReglasNumeracion.OrdenarPuntosDocumento(
            [new("p", "proyectos", 1), new("a", "actas", 0, Fijo: true), new("g", "asuntos-generales", 0, Fijo: true, Encabezado: true)],
            Secciones);

        Assert.Equal([1, 2, 3], numerados.Select(p => p.Numero));
    }
}
