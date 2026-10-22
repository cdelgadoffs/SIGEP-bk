using Sigep.Core.Sesiones;

namespace Sigep.Data.Entidades;

public abstract class DatosSesion
{
    public DateOnly Fecha { get; set; }
    public TipoSesion Tipo { get; set; }
    public bool Celebrada { get; set; }
    public DateTimeOffset? CelebradaEn { get; set; }
    public int? NumeroAncla { get; set; }
    public bool ListaCerrada { get; set; }
    public DateTimeOffset? HoraInicio { get; set; }
    public DateTimeOffset? HoraFin { get; set; }
    public string? FijosTratados { get; set; }
    public string? Asistentes { get; set; }
    public string? ActaBloques { get; set; }
    public DateTimeOffset CreadaEn { get; set; }
    public string? CreadaPor { get; set; }
    public int Version { get; set; } = 1;
}

public sealed class SesionEntidad : DatosSesion
{
    public static SesionEntidad Nueva(DateOnly fecha, DateTimeOffset ahora, string usuarioId) => new()
    {
        Fecha = fecha,
        Tipo = TipoSesion.Ordinaria,
        CreadaEn = ahora,
        CreadaPor = usuarioId,
    };
}

public sealed class ArchivoSesionEntidad : DatosSesion
{
    public required string GeneracionId { get; set; }

    public static ArchivoSesionEntidad Desde(SesionEntidad s, string generacionId) => new()
    {
        GeneracionId = generacionId,
        Fecha = s.Fecha,
        Tipo = s.Tipo,
        Celebrada = s.Celebrada,
        CelebradaEn = s.CelebradaEn,
        NumeroAncla = s.NumeroAncla,
        ListaCerrada = s.ListaCerrada,
        HoraInicio = s.HoraInicio,
        HoraFin = s.HoraFin,
        FijosTratados = s.FijosTratados,
        Asistentes = s.Asistentes,
        ActaBloques = s.ActaBloques,
        CreadaEn = s.CreadaEn,
        CreadaPor = s.CreadaPor,
        Version = s.Version,
    };
}
