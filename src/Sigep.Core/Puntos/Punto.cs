namespace Sigep.Core.Puntos;

public sealed record Punto(
    string Id,
    string Seccion,
    decimal Orden,
    string Contenido = "",
    string Remitente = "",
    bool Fijo = false,
    string? Clave = null,
    bool Encabezado = false,
    bool Tratado = true,
    string? TextoVotacion = null,
    DateTimeOffset? CreadoEn = null);

public sealed record PuntoNumerado(Punto Punto, int Numero);
