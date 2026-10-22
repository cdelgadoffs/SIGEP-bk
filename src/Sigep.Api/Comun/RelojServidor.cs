namespace Sigep.Api.Comun;

public sealed class RelojServidor(TimeProvider tiempo, IConfiguration configuracion)
{
    private readonly TimeZoneInfo _zona = TimeZoneInfo.FindSystemTimeZoneById(
        configuracion["Sigep:ZonaHoraria"] ?? "America/Mexico_City");

    public DateOnly Hoy() => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(tiempo.GetUtcNow(), _zona).DateTime);
}
