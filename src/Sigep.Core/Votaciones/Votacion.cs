namespace Sigep.Core.Votaciones;

public sealed record VotacionEntrada(
    string? Voto = null,
    string? Votacion = null,
    string? Estado = null,
    IReadOnlyList<string>? Quorum = null,
    string? Precision = null,
    string? Conocimiento = null,
    string? Complemento = null,
    string? TextoManual = null);

public sealed record VotacionAcuerdo(
    string Voto,
    string Votacion,
    string Estado,
    IReadOnlyList<string> Quorum,
    string Precision,
    string? TextoManual);

public sealed record VotacionInforme(string Conocimiento, string Complemento, string? TextoManual);

public sealed record LineaAcuerdo(string Prefijo, string Texto);
