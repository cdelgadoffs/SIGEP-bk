using Sigep.Core.Sesiones;

namespace Sigep.Core.Catalogos;

public sealed record PuntoFijoCatalogo(
    string Id,
    string Seccion,
    string Remitente,
    string Texto,
    IReadOnlyList<TipoSesion>? Tipos = null,
    string? Requiere = null,
    bool Encabezado = false,
    string? TextoVoto = null);
