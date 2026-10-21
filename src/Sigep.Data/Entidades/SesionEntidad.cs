using Sigep.Core.Sesiones;

namespace Sigep.Data.Entidades;

public sealed class SesionEntidad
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
    public DateTimeOffset CreadaEn { get; set; }
    public byte[] Version { get; set; } = [];
}
