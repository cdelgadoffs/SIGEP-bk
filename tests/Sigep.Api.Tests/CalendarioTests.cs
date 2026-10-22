using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sigep.Data;

namespace Sigep.Api.Tests;

[Collection(ColeccionApi.Nombre)]
public sealed class CalendarioTests(FabricaApi fabrica)
{
    private HttpClient Admin => fabrica.Cliente("Administrador");

    private static async Task<JsonElement> Ok(HttpResponseMessage respuesta)
    {
        var cuerpo = await respuesta.Content.ReadAsStringAsync();
        Assert.True(respuesta.IsSuccessStatusCode, $"{(int)respuesta.StatusCode}: {cuerpo}");
        return JsonDocument.Parse(cuerpo).RootElement;
    }

    private static async Task Error(HttpResponseMessage respuesta, HttpStatusCode estado, string codigo)
    {
        Assert.Equal(estado, respuesta.StatusCode);
        var error = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(codigo, error.GetProperty("codigo").GetString());
    }

    private Task<HttpResponseMessage> Generar(int anio, int diaSemana, bool sobrescribir = false, object[]? vacaciones = null) =>
        Admin.PostAsJsonAsync($"/calendarios/{anio}/generar", new { diaSemana, vacaciones = vacaciones ?? [], sobrescribir });

    private static List<string> SesionesDel(JsonElement sesiones, int anio) =>
        [.. sesiones.EnumerateArray().Select(s => s.GetProperty("id").GetString()!).Where(id => id.StartsWith($"{anio}-"))];

    private async Task EnBase(Func<SigepDbContext, Task> accion)
    {
        using var alcance = fabrica.Services.CreateScope();
        await accion(alcance.ServiceProvider.GetRequiredService<SigepDbContext>());
    }

    [Fact]
    public async Task GeneraElCalendarioYSusSesiones()
    {
        var resultado = await Ok(await Generar(2030, 3, vacaciones: [new { inicio = "2030-07-15", fin = "2030-07-31" }]));

        var calendario = resultado.GetProperty("calendario");
        Assert.Equal(2030, calendario.GetProperty("anio").GetInt32());
        Assert.Equal(3, calendario.GetProperty("diaSemana").GetInt32());
        Assert.Equal("2030-07-15", calendario.GetProperty("vacaciones")[0].GetProperty("inicio").GetString());
        Assert.Equal(0, calendario.GetProperty("asuetos").GetArrayLength());
        Assert.Equal(1, calendario.GetProperty("version").GetInt32());
        Assert.Equal("usuario-1", calendario.GetProperty("modificadoPor").GetString());
        Assert.Equal(JsonValueKind.Null, resultado.GetProperty("generacion").ValueKind);

        var fechas = SesionesDel(resultado.GetProperty("sesiones"), 2030);
        Assert.Equal(49, fechas.Count);
        Assert.Equal("2030-01-02", fechas[0]);
        Assert.DoesNotContain("2030-07-17", fechas);
        Assert.All(resultado.GetProperty("sesiones").EnumerateArray()
            .Where(s => s.GetProperty("id").GetString()!.StartsWith("2030-")),
            s => Assert.Equal("pendiente", s.GetProperty("estado").GetString()));

        var obtenido = await Ok(await fabrica.Cliente("Lector").GetAsync("/calendarios/2030"));
        Assert.Equal(1, obtenido.GetProperty("version").GetInt32());

        await Error(await Generar(2030, 3), HttpStatusCode.Conflict, "CALENDARIO_EXISTE");
    }

    [Fact]
    public async Task SinCalendarioObtenerDevuelveNull()
    {
        var respuesta = await fabrica.Cliente("Lector").GetAsync("/calendarios/2099");
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("null", await respuesta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task SobrescribirArchivaTodoElAnioYEmpiezaDeCero()
    {
        await Ok(await Generar(2031, 3));
        await EnBase(db => db.Sesiones.Where(s => s.Fecha == new DateOnly(2031, 1, 1))
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Celebrada, true).SetProperty(x => x.NumeroAncla, 40)));

        var resumen = await Ok(await Admin.GetAsync("/calendarios/2031/resumen-archivo"));
        Assert.Equal(53, resumen.GetProperty("sesiones").GetInt32());
        Assert.Equal(1, resumen.GetProperty("celebradas").GetInt32());
        Assert.Equal(0, resumen.GetProperty("puntos").GetInt32());

        var resultado = await Ok(await Generar(2031, 1, sobrescribir: true));

        var generacion = resultado.GetProperty("generacion");
        Assert.StartsWith("gen_", generacion.GetProperty("id").GetString());
        Assert.Equal(53, generacion.GetProperty("resumen").GetProperty("sesiones").GetInt32());
        Assert.Equal(3, generacion.GetProperty("calendario").GetProperty("diaSemana").GetInt32());
        Assert.Equal(2, resultado.GetProperty("calendario").GetProperty("version").GetInt32());

        var activas = resultado.GetProperty("sesiones").EnumerateArray()
            .Where(s => s.GetProperty("id").GetString()!.StartsWith("2031-")).ToList();
        Assert.Equal("2031-01-06", activas[0].GetProperty("id").GetString());
        Assert.Equal(1, activas[0].GetProperty("numeroSesion").GetInt32());
        Assert.All(activas, s => Assert.False(s.GetProperty("celebrada").GetBoolean()));

        await EnBase(async db => Assert.Equal(53, await db.ArchivoSesiones.CountAsync(s => s.Fecha.Year == 2031)));
        var generaciones = await Ok(await fabrica.Cliente("Lector").GetAsync("/calendarios/2031/generaciones"));
        Assert.Equal(1, generaciones.GetArrayLength());
    }

    [Fact]
    public async Task UnAsuetoMueveLaSesionYQuitarloLaRegresa()
    {
        await Ok(await Generar(2032, 3));

        var agregado = await Ok(await Admin.PostAsJsonAsync("/calendarios/2032/asuetos", new { fecha = "2032-01-07", destino = "2032-01-08" }));
        var fechas = SesionesDel(agregado.GetProperty("sesiones"), 2032);
        Assert.Contains("2032-01-08", fechas);
        Assert.DoesNotContain("2032-01-07", fechas);
        Assert.Equal("2032-01-08", agregado.GetProperty("calendario").GetProperty("asuetos")[0].GetProperty("destino").GetString());
        Assert.Equal(2, agregado.GetProperty("calendario").GetProperty("version").GetInt32());

        await Error(await Admin.PostAsJsonAsync("/calendarios/2032/asuetos", new { fecha = "2032-01-07", destino = "2032-01-06" }),
            HttpStatusCode.BadRequest, "VALIDACION");

        var quitado = await Ok(await Admin.DeleteAsync("/calendarios/2032/asuetos/2032-01-07"));
        fechas = SesionesDel(quitado.GetProperty("sesiones"), 2032);
        Assert.Contains("2032-01-07", fechas);
        Assert.DoesNotContain("2032-01-08", fechas);
        Assert.Equal(0, quitado.GetProperty("calendario").GetProperty("asuetos").GetArrayLength());

        await Error(await Admin.DeleteAsync("/calendarios/2032/asuetos/2032-01-07"), HttpStatusCode.NotFound, "NO_ENCONTRADO");
    }

    [Fact]
    public async Task NoSeReprogramaUnaSesionCelebrada()
    {
        await Ok(await Generar(2033, 3));
        await EnBase(db => db.Sesiones.Where(s => s.Fecha == new DateOnly(2033, 1, 5))
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Celebrada, true)));

        await Error(await Admin.PostAsJsonAsync("/calendarios/2033/asuetos", new { fecha = "2033-01-05", destino = "2033-01-06" }),
            HttpStatusCode.Conflict, "SESION_CELEBRADA");
    }

    [Fact]
    public async Task ElLectorNoEscribeNiVeElResumen()
    {
        var lector = fabrica.Cliente("Lector");
        await Error(await lector.PostAsJsonAsync("/calendarios/2034/generar", new { diaSemana = 3, vacaciones = Array.Empty<object>() }),
            HttpStatusCode.Forbidden, "NO_AUTORIZADO");
        await Error(await lector.GetAsync("/calendarios/2034/resumen-archivo"), HttpStatusCode.Forbidden, "NO_AUTORIZADO");
        await Error(await lector.DeleteAsync("/calendarios/2034/asuetos/2034-01-04"), HttpStatusCode.Forbidden, "NO_AUTORIZADO");
    }

    [Fact]
    public async Task ValidaLosDatos()
    {
        await Error(await Generar(2035, 6), HttpStatusCode.BadRequest, "VALIDACION");
        await Error(await Generar(1999, 3), HttpStatusCode.BadRequest, "VALIDACION");
        await Error(await Generar(2035, 3, vacaciones: [new { inicio = "2035-08-10", fin = "2035-08-01" }]),
            HttpStatusCode.BadRequest, "VALIDACION");
        await Error(await Generar(2035, 3, vacaciones: [new { inicio = "10/08/2035", fin = "2035-08-01" }]),
            HttpStatusCode.BadRequest, "VALIDACION");
        await Error(await Admin.PostAsync("/calendarios/2035/generar", new StringContent("{ no es json", Encoding.UTF8, "application/json")),
            HttpStatusCode.BadRequest, "VALIDACION");
        await Error(await Admin.PostAsJsonAsync("/calendarios/2035/asuetos", new { fecha = "2035-01-03", destino = "2035-01-04" }),
            HttpStatusCode.NotFound, "NO_ENCONTRADO");
        await EnBase(async db => Assert.False(await db.Calendarios.AnyAsync(c => c.Anio == 2035)));
    }
}
