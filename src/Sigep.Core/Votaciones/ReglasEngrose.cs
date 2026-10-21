using System.Text.RegularExpressions;
using Sigep.Core.Catalogos;
using Sigep.Core.Comun;
using Sigep.Core.Organo;
using Sigep.Core.Sesiones;

namespace Sigep.Core.Votaciones;

public sealed record Firma(string Nombre, string Cargo1, string Cargo2);

public sealed record Engrose(string Parrafo, Firma FirmaPresidente, Firma FirmaSecretario);

public sealed record DatosEngrose(
    bool Fijo,
    bool Confidencial,
    VotacionEntrada? Votacion,
    DateOnly FechaSesion,
    TipoSesion TipoSesion,
    Integrante? Presidente,
    string? NombreSecretario);

public static partial class ReglasEngrose
{
    private const string DescriptorPorOmision = "por unanimidad de votos";

    [GeneratedRegex(@"^(el|la)\s+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex ArticuloInicial();

    public static Engrose? EngroseDePunto(DatosEngrose datos, CatalogosVotacion catalogos, TextoEngrose? texto)
    {
        if (texto is null || datos.Fijo || datos.Confidencial) return null;

        string descriptor;
        try
        {
            descriptor = Descriptor(datos.Votacion, catalogos);
        }
        catch (ReglaException)
        {
            descriptor = DescriptorPorOmision;
        }

        var parrafo = texto.Texto
            .ReemplazarPrimero("{votacion}", descriptor)
            .ReemplazarPrimero("{tipo}", datos.TipoSesion == TipoSesion.Ordinaria ? "ordinaria" : "extraordinaria")
            .ReemplazarPrimero("{fecha}", Fechas.FechaEnLetras(datos.FechaSesion));

        var presidente = datos.Presidente is { } p
            ? $"{ArticuloInicial().Replace(p.Tratamiento, "")} {p.Nombre}".Trim().ToUpperInvariant()
            : "<<presidente>>";
        var secretario = datos.NombreSecretario?.ToUpperInvariant() ?? "<<secretario>>";

        return new Engrose(
            parrafo,
            new Firma(presidente, texto.CargoPresidente[0], texto.CargoPresidente[1]),
            new Firma(secretario, texto.CargoSecretario[0], texto.CargoSecretario[1]));
    }

    private static string Descriptor(VotacionEntrada? entrada, CatalogosVotacion catalogos)
    {
        var norm = ReglasVotacion.ValidarVotacion(entrada ?? new VotacionEntrada(), catalogos);
        var voto = catalogos.TiposVoto.First(v => v.Id == norm.Voto);
        var votacion = catalogos.TiposVotacion.First(v => v.Id == norm.Votacion);

        if (voto.VotosRequeridos > 0)
        {
            return $"{voto.Frase}, con el voto en contra de {ReglasVotacion.NombresQuorum(norm.Quorum, catalogos)},";
        }
        var basico = voto.FraseEngrose ?? voto.Frase;
        if (voto.SinVotacion) return $"{basico},";
        return voto.AdmitePrecision && votacion.AdmitePrecision ? $"{basico}, en {votacion.Nombre}," : basico;
    }

    private static string ReemplazarPrimero(this string texto, string buscado, string reemplazo)
    {
        var i = texto.IndexOf(buscado, StringComparison.Ordinal);
        return i < 0 ? texto : string.Concat(texto.AsSpan(0, i), reemplazo, texto.AsSpan(i + buscado.Length));
    }
}
