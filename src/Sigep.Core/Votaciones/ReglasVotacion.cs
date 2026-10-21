using System.Text.RegularExpressions;
using Sigep.Core.Catalogos;

namespace Sigep.Core.Votaciones;

public static partial class ReglasVotacion
{
    public const int MaxTexto = 20000;
    public const int MaxItemsAcuerdo = 19;
    public const string QuorumPendiente = "<<pendiente>>";

    private static readonly string[] Ordinales =
        ["PRIMERO", "SEGUNDO", "TERCERO", "CUARTO", "QUINTO", "SEXTO", "SÉPTIMO", "OCTAVO", "NOVENO", "DÉCIMO"];

    [GeneratedRegex(
        @"^\*{0,2}(ÚNICO|PRIMERO|SEGUNDO|TERCERO|CUARTO|QUINTO|SEXTO|SÉPTIMO|OCTAVO|NOVENO|DÉCIMO[A-ZÁÉÍÓÚ\s]*)\*{0,2}\.\*{0,2}\s*",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex PrefijoEscrito();

    public static VotacionAcuerdo ValidarVotacion(VotacionEntrada entrada, CatalogosVotacion catalogos)
    {
        var textoManual = ValidarTextoManual(entrada.TextoManual);
        var voto = Elegir(catalogos.TiposVoto, entrada.Voto, v => v.Id, "Tipo de voto inválido.");
        var votacion = Elegir(catalogos.TiposVotacion, entrada.Votacion, v => v.Id, "Tipo de votación inválido.");
        var estado = Elegir(catalogos.EstadosVoto, entrada.Estado, e => e.Id, "Estado de la votación inválido.");

        var quorum = entrada.Quorum ?? [];
        var ids = catalogos.Integrantes.Select(i => i.Id).ToHashSet();
        if (quorum.Distinct().Count() != quorum.Count || !quorum.All(ids.Contains))
        {
            throw Invalido("Quórum inválido.");
        }
        if (quorum.Count > voto.VotosRequeridos)
        {
            throw Invalido($"El voto elegido admite como máximo {voto.VotosRequeridos} integrante(s) en el quórum.");
        }

        var precision = entrada.Precision ?? "";
        if (precision.Length > MaxTexto) throw Invalido("La precisión es demasiado larga.");
        var admitePrecision = voto.AdmitePrecision && votacion.AdmitePrecision;

        return new VotacionAcuerdo(voto.Id, votacion.Id, estado.Id, [.. quorum], admitePrecision ? precision : "", textoManual);
    }

    public static VotacionInforme ValidarInforme(VotacionEntrada entrada, CatalogosVotacion catalogos)
    {
        var textoManual = ValidarTextoManual(entrada.TextoManual);
        var tipo = Elegir(catalogos.TiposConocimiento, entrada.Conocimiento, t => t.Id, "Tipo de conocimiento inválido.");
        var complemento = entrada.Complemento ?? "";
        if (complemento.Length > MaxTexto) throw Invalido("El complemento es demasiado largo.");
        return new VotacionInforme(tipo.Id, tipo.AdmiteComplemento ? complemento : "", textoManual);
    }

    public static string PrefijoOrdinal(int indice, int total, bool sinUnico = false)
    {
        if (total <= 1) return sinUnico ? "PRIMERO" : "ÚNICO";
        if (indice < 0 || indice >= MaxItemsAcuerdo)
        {
            throw Invalido($"Un acuerdo admite como máximo {MaxItemsAcuerdo} ítems.");
        }
        return indice < Ordinales.Length ? Ordinales[indice] : $"DÉCIMO {Ordinales[indice - Ordinales.Length]}";
    }

    public static IReadOnlyList<LineaAcuerdo> LineasDeAcuerdo(IEnumerable<string> parrafos)
    {
        var textos = parrafos
            .Select(p => p.Replace('\n', ' ').Trim())
            .Where(p => p.Length > 0)
            .ToList();
        if (textos.Count > MaxItemsAcuerdo)
        {
            throw Invalido($"Un acuerdo admite como máximo {MaxItemsAcuerdo} ítems.");
        }
        return textos
            .Select((texto, i) => new LineaAcuerdo(PrefijoOrdinal(i, textos.Count), PrefijoEscrito().Replace(texto, "").Trim()))
            .ToList();
    }

    public static string TextoDePunto(VotacionEntrada? entrada, bool esInforme, IReadOnlyList<LineaAcuerdo> lineas, CatalogosVotacion catalogos)
    {
        if (entrada?.TextoManual is { } manual) return manual;
        try
        {
            return esInforme ? TextoInforme(entrada, catalogos) : TextoVotacion(entrada, lineas, catalogos);
        }
        catch (ReglaException)
        {
            return "";
        }
    }

    public static string TextoInforme(VotacionEntrada? entrada, CatalogosVotacion catalogos)
    {
        var informe = ValidarInforme(entrada ?? new VotacionEntrada(), catalogos);
        var tipo = catalogos.TiposConocimiento.First(t => t.Id == informe.Conocimiento);
        if (!tipo.AdmiteComplemento) return tipo.Texto ?? "";
        var extra = informe.Complemento.Trim();
        return extra.Length > 0 ? $"{tipo.TextoBase} {extra}." : "";
    }

    public static string TextoVotacion(VotacionEntrada? entrada, IReadOnlyList<LineaAcuerdo> lineas, CatalogosVotacion catalogos)
    {
        var norm = ValidarVotacion(entrada ?? new VotacionEntrada(), catalogos);
        var voto = catalogos.TiposVoto.First(v => v.Id == norm.Voto);
        var votacion = catalogos.TiposVotacion.First(v => v.Id == norm.Votacion);
        var estado = catalogos.EstadosVoto.First(e => e.Id == norm.Estado);
        var unico = lineas.Count == 1 ? EnMinuscula(SinPuntoFinal(lineas[0].Texto)) : null;

        if (voto.VotosRequeridos > 0)
        {
            var basico = $"El Pleno, {voto.Frase}, con el voto en contra de {NombresQuorum(norm.Quorum, catalogos)}, {estado.Nombre}";
            return unico is null ? $"{basico}:" : $"{basico} {unico}.";
        }

        string completo;
        if (voto.SinVotacion) completo = $"El Pleno, {voto.Frase}.";
        else if (voto.AdmitePrecision && votacion.AdmitePrecision && norm.Precision.Length > 0)
        {
            completo = $"El Pleno, {voto.Frase} de votos, con la precisión de que {norm.Precision}, {estado.Nombre}.";
        }
        else completo = $"El Pleno, en {votacion.Nombre}, {voto.Frase}, {estado.Nombre}.";

        return unico is null ? completo : $"{SinPuntoFinal(completo)}, {unico}.";
    }

    internal static string NombresQuorum(IReadOnlyList<string> quorum, CatalogosVotacion catalogos)
    {
        var nombres = quorum.Select(id =>
        {
            var integrante = catalogos.Integrantes.FirstOrDefault(i => i.Id == id);
            return integrante is null ? id : $"{integrante.Tratamiento} {integrante.Nombre}".Trim();
        });
        var texto = string.Join(" y ", nombres);
        return texto.Length > 0 ? texto : QuorumPendiente;
    }

    private static string? ValidarTextoManual(string? texto)
    {
        if (texto is { Length: > MaxTexto }) throw Invalido("El texto de la votación es inválido o demasiado largo.");
        return texto;
    }

    private static T Elegir<T>(IReadOnlyList<T> lista, string? id, Func<T, string> idDe, string mensaje)
    {
        var opcion = id is null ? lista.FirstOrDefault() : lista.FirstOrDefault(o => idDe(o) == id);
        return opcion ?? throw Invalido(mensaje);
    }

    private static string SinPuntoFinal(string texto)
    {
        var recortado = texto.TrimEnd();
        return recortado.EndsWith('.') ? recortado[..^1] : texto;
    }

    private static string EnMinuscula(string texto) =>
        texto.Length == 0 ? texto : char.ToLowerInvariant(texto[0]) + texto[1..];

    private static ReglaException Invalido(string mensaje) => new("VALIDACION", mensaje);
}
