using System.Data;
using Microsoft.EntityFrameworkCore;
using Sigep.Api.Autenticacion;
using Sigep.Api.Sesiones;
using Sigep.Core;
using Sigep.Core.Calendarios;
using Sigep.Core.Sesiones;
using Sigep.Data;
using Sigep.Data.Entidades;
using static Sigep.Api.Calendarios.ModelosCalendario;

namespace Sigep.Api.Calendarios;

public sealed class ServicioCalendario(SigepDbContext db, ServicioSesiones sesiones, TimeProvider tiempo)
{
    public async Task<CalendarioRespuesta?> ObtenerAsync(int anio, CancellationToken cancelacion)
    {
        ReglasCalendario.ValidarAnio(anio);
        var calendario = await db.Calendarios.AsNoTracking().SingleOrDefaultAsync(c => c.Anio == anio, cancelacion);
        return calendario is null ? null : Respuesta(calendario);
    }

    public async Task<IReadOnlyList<GeneracionRespuesta>> ListarGeneracionesAsync(int anio, CancellationToken cancelacion)
    {
        ReglasCalendario.ValidarAnio(anio);
        var generaciones = await db.Generaciones.AsNoTracking()
            .Where(g => g.Anio == anio)
            .OrderByDescending(g => g.CreadoEn)
            .ToListAsync(cancelacion);
        return [.. generaciones.Select(Respuesta)];
    }

    public async Task<ResumenArchivo> ResumenArchivoAsync(int anio, CancellationToken cancelacion)
    {
        ReglasCalendario.ValidarAnio(anio);
        return Resumen(await SesionesDelAnio(anio).AsNoTracking().ToListAsync(cancelacion));
    }

    public async Task<CalendarioGenerado> GenerarAsync(
        int anio, GenerarCalendarioSolicitud solicitud, Usuario usuario, CancellationToken cancelacion)
    {
        ReglasCalendario.ValidarAnio(anio);
        if (solicitud.DiaSemana is not (>= 1 and <= 5))
        {
            throw new ReglaException("VALIDACION", "El día de sesión debe ser de lunes a viernes.");
        }
        var calendario = new Calendario(anio, (DayOfWeek)solicitud.DiaSemana.Value, PeriodosValidos(solicitud.Vacaciones), []);
        ReglasCalendario.ValidarCalendario(calendario);
        var sobrescribir = solicitud.Sobrescribir == true;

        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancelacion);
        var existente = await db.Calendarios.SingleOrDefaultAsync(c => c.Anio == anio, cancelacion);
        if (existente is not null && !sobrescribir)
        {
            throw new ReglaException("CALENDARIO_EXISTE", $"Ya existe un calendario para {anio}. Marca «Sobrescribir» para regenerarlo.");
        }

        var ahora = tiempo.GetUtcNow();
        var archivar = sobrescribir ? await SesionesDelAnio(anio).ToListAsync(cancelacion) : [];
        GeneracionEntidad? generacion = null;
        if (existente is not null || archivar.Count > 0)
        {
            generacion = new GeneracionEntidad
            {
                Id = $"gen_{Guid.NewGuid()}",
                Anio = anio,
                CreadoEn = ahora,
                CreadoPor = usuario.Id,
                Calendario = existente is null ? null : Json(Respuesta(existente)),
                Resumen = Json(Resumen(archivar)),
            };
            db.Generaciones.Add(generacion);
            db.ArchivoSesiones.AddRange(archivar.Select(s => ArchivoSesionEntidad.Desde(s, generacion.Id)));
            db.Sesiones.RemoveRange(archivar);
            await db.SaveChangesAsync(cancelacion);
        }

        var vigentes = (await db.Sesiones.Select(s => s.Fecha).ToListAsync(cancelacion)).ToHashSet();
        db.Sesiones.AddRange(ReglasCalendario.GenerarFechasAnuales(calendario)
            .Where(f => !vigentes.Contains(f))
            .Select(f => SesionEntidad.Nueva(f, ahora, usuario.Id)));

        var registro = existente ?? db.Calendarios.Add(new CalendarioEntidad
        {
            Anio = anio, Vacaciones = "[]", Asuetos = "[]", ModificadoPor = usuario.Id, Version = 0,
        }).Entity;
        registro.DiaSemana = solicitud.DiaSemana.Value;
        registro.Vacaciones = Json(calendario.Vacaciones.Select(v => new VacacionDto(Iso(v.Inicio), Iso(v.Fin))));
        registro.Asuetos = "[]";
        Tocar(registro, ahora, usuario);

        await db.SaveChangesAsync(cancelacion);
        await transaccion.CommitAsync(cancelacion);

        return new CalendarioGenerado(
            Respuesta(registro),
            await sesiones.ListarAsync(usuario, cancelacion),
            generacion is null ? null : Respuesta(generacion));
    }

    public async Task<CalendarioYSesiones> AgregarAsuetoAsync(
        int anio, AsuetoDto? solicitud, Usuario usuario, CancellationToken cancelacion)
    {
        ReglasCalendario.ValidarAnio(anio);
        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancelacion);
        var registro = await ExigirCalendario(anio, cancelacion);
        var calendario = ADominio(registro);
        var asueto = AsuetoValido(solicitud);
        ReglasCalendario.ValidarAsueto(calendario, asueto);

        var origen = await db.Sesiones.FindAsync([asueto.Fecha], cancelacion);
        ReglasCalendario.ValidarOrigenAsueto(origen is null ? null : ServicioSesiones.ADominio(origen), asueto.Fecha, tienePuntos: false);
        var destino = await db.Sesiones.FindAsync([asueto.Destino], cancelacion);
        ReglasCalendario.ValidarDestinoAsueto(destino is null ? null : ServicioSesiones.ADominio(destino));

        var ahora = tiempo.GetUtcNow();
        db.Sesiones.Remove(origen!);
        if (destino is null) db.Sesiones.Add(SesionEntidad.Nueva(asueto.Destino, ahora, usuario.Id));
        registro.Asuetos = Json(Asuetos(registro).Append(new AsuetoDto(Iso(asueto.Fecha), Iso(asueto.Destino))));
        Tocar(registro, ahora, usuario);

        await db.SaveChangesAsync(cancelacion);
        await transaccion.CommitAsync(cancelacion);
        return new CalendarioYSesiones(Respuesta(registro), await sesiones.ListarAsync(usuario, cancelacion));
    }

    public async Task<CalendarioYSesiones> QuitarAsuetoAsync(
        int anio, string fechaTexto, Usuario usuario, CancellationToken cancelacion)
    {
        ReglasCalendario.ValidarAnio(anio);
        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancelacion);
        var registro = await ExigirCalendario(anio, cancelacion);
        var calendario = ADominio(registro);
        var fecha = Fecha(fechaTexto);
        var asueto = calendario.Asuetos.FirstOrDefault(a => a.Fecha == fecha)
            ?? throw new ReglaException("NO_ENCONTRADO", $"No hay un asueto registrado el {fechaTexto}.");

        var destino = await db.Sesiones.FindAsync([asueto.Destino], cancelacion);
        ReglasCalendario.ValidarRetornoAsueto(destino is null ? null : ServicioSesiones.ADominio(destino), asueto, tienePuntos: false);
        var origen = await db.Sesiones.FindAsync([asueto.Fecha], cancelacion);

        var ahora = tiempo.GetUtcNow();
        if (destino is not null) db.Sesiones.Remove(destino);
        if (origen is null && !ReglasCalendario.EnVacaciones(calendario.Vacaciones, asueto.Fecha))
        {
            db.Sesiones.Add(SesionEntidad.Nueva(asueto.Fecha, ahora, usuario.Id));
        }
        registro.Asuetos = Json(Asuetos(registro).Where(a => a.Fecha != Iso(asueto.Fecha)));
        Tocar(registro, ahora, usuario);

        await db.SaveChangesAsync(cancelacion);
        await transaccion.CommitAsync(cancelacion);
        return new CalendarioYSesiones(Respuesta(registro), await sesiones.ListarAsync(usuario, cancelacion));
    }

    private IQueryable<SesionEntidad> SesionesDelAnio(int anio) =>
        db.Sesiones.Where(s => s.Fecha >= new DateOnly(anio, 1, 1) && s.Fecha <= new DateOnly(anio, 12, 31));

    private async Task<CalendarioEntidad> ExigirCalendario(int anio, CancellationToken cancelacion) =>
        await db.Calendarios.SingleOrDefaultAsync(c => c.Anio == anio, cancelacion)
        ?? throw new ReglaException("NO_ENCONTRADO", $"Aún no hay calendario para {anio}. Genera el calendario primero.");

    private static void Tocar(CalendarioEntidad registro, DateTimeOffset ahora, Usuario usuario)
    {
        registro.Version += 1;
        registro.ModificadoEn = ahora;
        registro.ModificadoPor = usuario.Id;
    }

    private static ResumenArchivo Resumen(IReadOnlyCollection<SesionEntidad> sesionesDelAnio) => new(
        sesionesDelAnio.Count,
        sesionesDelAnio.Count(s => s.Celebrada),
        sesionesDelAnio.Count(s => s.Tipo == TipoSesion.Extraordinaria),
        Puntos: 0,
        Archivos: 0);
}
