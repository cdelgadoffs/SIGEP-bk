namespace Sigep.Core.Sesiones;

public sealed record SesionCalculada(
    Sesion Sesion,
    EstadoSesion Estado,
    int? NumeroSesion);
