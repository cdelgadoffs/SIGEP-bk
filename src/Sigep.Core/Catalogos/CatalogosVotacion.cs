using Sigep.Core.Organo;

namespace Sigep.Core.Catalogos;

public sealed record TipoVoto(
    string Id,
    string Nombre,
    string Frase,
    string? FraseEngrose = null,
    int VotosRequeridos = 0,
    bool SinVotacion = false,
    bool AdmitePrecision = false);

public sealed record TipoVotacion(string Id, string Nombre, bool AdmitePrecision = false);

public sealed record EstadoVoto(string Id, string Nombre);

public sealed record TipoConocimiento(
    string Id,
    string Nombre,
    string? Texto = null,
    string? TextoBase = null,
    bool AdmiteComplemento = false);

public sealed record TextoEngrose(
    string Texto,
    IReadOnlyList<string> CargoPresidente,
    IReadOnlyList<string> CargoSecretario);

public sealed record CatalogosVotacion(
    IReadOnlyList<TipoVoto> TiposVoto,
    IReadOnlyList<TipoVotacion> TiposVotacion,
    IReadOnlyList<EstadoVoto> EstadosVoto,
    IReadOnlyList<TipoConocimiento> TiposConocimiento,
    IReadOnlyList<Integrante> Integrantes);
