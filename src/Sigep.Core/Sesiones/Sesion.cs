namespace Sigep.Core.Sesiones;

public sealed record Sesion(
    DateOnly Fecha,
    TipoSesion Tipo = TipoSesion.Ordinaria,
    bool Celebrada = false,
    int? NumeroAncla = null,
    IReadOnlyDictionary<string, bool>? FijosTratados = null);
