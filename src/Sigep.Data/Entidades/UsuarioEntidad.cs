namespace Sigep.Data.Entidades;

public sealed class UsuarioEntidad
{
    public required string Id { get; set; }
    public int Expediente { get; set; }
    public required string Nombre { get; set; }
    public string? Correo { get; set; }
    public required string Rol { get; set; }
    public bool Activo { get; set; } = true;
    public int Version { get; set; } = 1;
    public DateTimeOffset CreadoEn { get; set; }
    public required string CreadoPor { get; set; }
    public DateTimeOffset ModificadoEn { get; set; }
    public required string ModificadoPor { get; set; }
}

public sealed class EventoAccesoEntidad
{
    public long Secuencia { get; set; }
    public required string Accion { get; set; }
    public required string UsuarioId { get; set; }
    public required string UsuarioNombre { get; set; }
    public int Expediente { get; set; }
    public string? Antes { get; set; }
    public string? Despues { get; set; }
    public required string AutorId { get; set; }
    public required string AutorNombre { get; set; }
    public DateTimeOffset Fecha { get; set; }
}
