using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Sigep.Api.Tests;

[Collection(ColeccionApi.Nombre)]
public sealed class ApiTests(FabricaApi fabrica)
{
    [Fact]
    public async Task SaludNoPideSesion()
    {
        var respuesta = await fabrica.Cliente(null).GetAsync("/salud");
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
    }

    [Theory]
    [InlineData(null, "acceso", HttpStatusCode.Unauthorized)]
    [InlineData("ninguno", "acceso", HttpStatusCode.Forbidden)]
    [InlineData("Lector", "otro", HttpStatusCode.Forbidden)]
    public async Task SinTokenRolOScopeRespondeNoAutorizado(string? rol, string scope, HttpStatusCode esperado)
    {
        var respuesta = await fabrica.Cliente(rol, scope).GetAsync("/catalogos");
        Assert.Equal(esperado, respuesta.StatusCode);
        var error = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("NO_AUTORIZADO", error.GetProperty("codigo").GetString());
        Assert.False(string.IsNullOrEmpty(error.GetProperty("mensaje").GetString()));
    }

    [Theory]
    [InlineData("Administrador", "administrador")]
    [InlineData("Lector", "lector")]
    public async Task InfoUsuarioDevuelveElRolDelToken(string rolEntra, string rol)
    {
        var usuario = await fabrica.Cliente(rolEntra).GetFromJsonAsync<JsonElement>("/info/usuario");
        Assert.Equal("usuario-1", usuario.GetProperty("id").GetString());
        Assert.Equal("Persona de Prueba", usuario.GetProperty("nombre").GetString());
        Assert.Equal("prueba@sigep.mx", usuario.GetProperty("correo").GetString());
        Assert.Equal(rol, usuario.GetProperty("rol").GetString());
    }

    [Fact]
    public async Task CatalogosDevuelveLaSemillaEnOrden()
    {
        var catalogos = await fabrica.Cliente("Lector").GetFromJsonAsync<JsonElement>("/catalogos");

        Assert.Equal(15, catalogos.EnumerateObject().Count());
        var secciones = catalogos.GetProperty("secciones").EnumerateArray().ToList();
        Assert.Equal(
            ["actas", "proyectos-de-acuerdo", "tomas-de-nota-licencias", "informes", "asuntos-generales"],
            secciones.Select(s => s.GetProperty("id").GetString()));
        Assert.Equal("id", secciones[0].EnumerateObject().First().Name);
        Assert.True(secciones[0].GetProperty("soloPuntosFijos").GetBoolean());
        Assert.False(secciones[3].GetProperty("requiereAcuerdo").GetBoolean());
        Assert.Equal(2, secciones[2].GetProperty("primerNumeroArchivo").GetInt32());
        var grado = catalogos.GetProperty("grados")[1];
        Assert.Equal("maestra", grado.GetProperty("titulo").GetProperty("femenino").GetString());
        Assert.Equal(12, catalogos.GetProperty("remitentes").GetArrayLength());
    }

    [Fact]
    public async Task SesionesCalculaEstadosYNumeros()
    {
        var sesiones = (await fabrica.Cliente("Administrador").GetFromJsonAsync<JsonElement>("/sesiones"))
            .EnumerateArray().Where(s => s.GetProperty("id").GetString()!.StartsWith("2026-"))
            .ToDictionary(s => s.GetProperty("id").GetString()!);

        Assert.Equal(5, sesiones.Count);
        AssertSesion(sesiones["2026-10-07"], "ordinaria", "celebrada", 31);
        AssertSesion(sesiones["2026-10-09"], "extraordinaria", "celebrada", 1);
        AssertSesion(sesiones["2026-10-14"], "ordinaria", "no-celebrada", null);
        AssertSesion(sesiones["2026-10-22"], "ordinaria", "proxima", 32);
        AssertSesion(sesiones["2026-10-28"], "ordinaria", "pendiente", 33);

        var hoy = sesiones["2026-10-22"];
        Assert.True(hoy.GetProperty("enCurso").GetBoolean());
        Assert.True(hoy.GetProperty("listaCerrada").GetBoolean());
        Assert.Equal(1, hoy.GetProperty("version").GetInt32());
        Assert.Equal(JsonValueKind.Null, hoy.GetProperty("actaBloques").ValueKind);

        var celebrada = sesiones["2026-10-07"];
        Assert.Equal(DateTimeOffset.Parse("2026-10-07T19:05:00Z"), celebrada.GetProperty("horaFin").GetDateTimeOffset());
        Assert.Equal("doc", celebrada.GetProperty("actaBloques").GetProperty("intro").GetProperty("type").GetString());
        Assert.Equal("Ana", celebrada.GetProperty("asistentes")[0].GetProperty("nombre").GetString());
        Assert.Equal(JsonValueKind.Object, sesiones["2026-10-09"].GetProperty("actaBloques").ValueKind);
    }

    [Fact]
    public async Task ElLectorNoRecibeElActaEditada()
    {
        var sesiones = await fabrica.Cliente("Lector").GetFromJsonAsync<JsonElement>("/sesiones");
        Assert.All(sesiones.EnumerateArray(), s => Assert.Equal(JsonValueKind.Null, s.GetProperty("actaBloques").ValueKind));
    }

    private static void AssertSesion(JsonElement sesion, string tipo, string estado, int? numero)
    {
        Assert.Equal(tipo, sesion.GetProperty("tipo").GetString());
        Assert.Equal(estado, sesion.GetProperty("estado").GetString());
        var valor = sesion.GetProperty("numeroSesion");
        Assert.Equal(numero, valor.ValueKind == JsonValueKind.Null ? null : valor.GetInt32());
    }
}
