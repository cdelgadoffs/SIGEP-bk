using Sigep.Core.Catalogos;
using Sigep.Core.Organo;

namespace Sigep.Core.Tests.Votaciones;

internal static class Datos
{
    public static readonly Integrante Ana = new("i1", "Ana Pérez", "la maestra");
    public static readonly Integrante Luis = new("i2", "Luis Gómez", "el licenciado");

    public static readonly CatalogosVotacion CatalogoVotacion = new(
        TiposVoto:
        [
            new("unanimidad", "por unanimidad", "por unanimidad", FraseEngrose: "por unanimidad de votos", AdmitePrecision: true),
            new("mayoria-4", "por mayoría de 4 votos", "por mayoría de cuatro votos", VotosRequeridos: 1),
            new("mayoria-3", "por mayoría de 3 votos", "por mayoría de tres votos", VotosRequeridos: 2),
            new("retirar", "acuerda retirar", "acuerda retirar", FraseEngrose: "por decisión de retirar el asunto", SinVotacion: true),
        ],
        TiposVotacion:
        [
            new("economica", "votación económica"),
            new("concurrente", "votación concurrente", AdmitePrecision: true),
        ],
        EstadosVoto: [new("aprueba", "aprueba"), new("acuerda", "acuerda")],
        TiposConocimiento:
        [
            new("simple", "Simple", Texto: "El Pleno toma conocimiento del informe presentado."),
            new("extendido", "Extendido", TextoBase: "El Pleno toma conocimiento de", AdmiteComplemento: true),
        ],
        Integrantes: [Ana, Luis]);

    public static readonly TextoEngrose TextoDeEngrose = new(
        "Así lo aprobaron {votacion} las personas integrantes del Pleno, en sesión {tipo} de {fecha}.",
        ["PRESIDENTE", "DEL ÓRGANO"],
        ["SECRETARIO EJECUTIVO", "DEL PLENO"]);
}
