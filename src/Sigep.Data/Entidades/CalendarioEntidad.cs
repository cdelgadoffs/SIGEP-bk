namespace Sigep.Data.Entidades;

public sealed class CalendarioEntidad
{
    public int Anio { get; set; }
    public int DiaSemana { get; set; }
    public required string Vacaciones { get; set; }
    public required string Asuetos { get; set; }
    public int Version { get; set; } = 1;
    public DateTimeOffset ModificadoEn { get; set; }
    public required string ModificadoPor { get; set; }
}

public sealed class GeneracionEntidad
{
    public required string Id { get; set; }
    public int Anio { get; set; }
    public DateTimeOffset CreadoEn { get; set; }
    public required string CreadoPor { get; set; }
    public string? Calendario { get; set; }
    public required string Resumen { get; set; }
}
