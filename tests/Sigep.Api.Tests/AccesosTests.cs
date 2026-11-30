using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Sigep.Api.Autenticacion;

namespace Sigep.Api.Tests;

[Collection(ColeccionApi.Nombre)]
public sealed class AccesosTests(FabricaApi fabrica)
{
    private static int _expediente = 5000;

    private static int Nuevo() => Interlocked.Increment(ref _expediente);

    private HttpClient Ti => fabrica.Cliente("TI");

    private static async Task<JsonElement> Ok(HttpResponseMessage respuesta)
    {
        var cuerpo = await respuesta.Content.ReadAsStringAsync();
        Assert.True(respuesta.IsSuccessStatusCode, $"{(int)respuesta.StatusCode}: {cuerpo}");
        return JsonDocument.Parse(cuerpo).RootElement;
    }

    private static async Task Error(HttpResponseMessage respuesta, HttpStatusCode estado, string codigo)
    {
        var cuerpo = await respuesta.Content.ReadAsStringAsync();
        Assert.True(estado == respuesta.StatusCode, $"{(int)respuesta.StatusCode}: {cuerpo}");
        Assert.Equal(codigo, JsonDocument.Parse(cuerpo).RootElement.GetProperty("codigo").GetString());
    }

    private static string? Texto(JsonElement e, string campo) => e.GetProperty(campo).GetString();

    private Task<HttpResponseMessage> Registrar(int expediente, string rol = "lector", string? correo = null) =>
        Ti.PostAsJsonAsync("/usuarios", new { expediente, nombre = $"Persona {expediente}", correo, rol });

    private static Task<HttpResponseMessage> Editar(HttpClient cliente, JsonElement usuario, object cambios) =>
        cliente.PutAsJsonAsync($"/usuarios/{Texto(usuario, "id")}", cambios);

    private static int Version(JsonElement e) => e.GetProperty("version").GetInt32();

    [Fact]
    public async Task ElMismoTiEntraPorEntraYPorSiseg()
    {
        var porEntra = await Ok(await fabrica.ConToken(FabricaApi.TokenEntra(FabricaApi.OidTi)).GetAsync("/info/usuario"));
        var porSiseg = await Ok(await Ti.GetAsync("/info/usuario"));
        Assert.Equal("ti:ti-1", Texto(porEntra, "id"));
        Assert.Equal("ti:ti-1", Texto(porSiseg, "id"));
        Assert.Equal("administrador-ti", Texto(porEntra, "rol"));
        Assert.Equal("administrador-ti", Texto(porSiseg, "rol"));
        Assert.Equal("entra", Texto(porEntra, "origen"));
        Assert.Equal("siseg", Texto(porSiseg, "origen"));
    }

    [Fact]
    public async Task EntraSinConfigurarNoTieneRolAunqueTraigaAppRoles()
    {
        var cliente = fabrica.ConToken(FabricaApi.TokenEntra("otro-oid"));
        Assert.Null(Texto(await Ok(await cliente.GetAsync("/info/usuario")), "rol"));
        await Error(await cliente.GetAsync("/sesiones"), HttpStatusCode.Forbidden, "NO_AUTORIZADO");
        await Error(await cliente.GetAsync("/usuarios"), HttpStatusCode.Forbidden, "NO_AUTORIZADO");
    }

    public static TheoryData<string> TokensInvalidos() => new(
        FabricaApi.TokenEntra(FabricaApi.OidTi, firmaValida: false),
        FabricaApi.TokenEntra(FabricaApi.OidTi, scope: "otro"),
        FabricaApi.TokenEntra(FabricaApi.OidTi, audiencia: "otra"),
        FabricaApi.TokenEntra(FabricaApi.OidTi, tenant: "otro"),
        "basura",
        "a.b.c");

    [Theory]
    [MemberData(nameof(TokensInvalidos), DisableDiscoveryEnumeration = true)]
    public async Task UnTokenInvalidoResponde401(string token) =>
        await Error(await fabrica.ConToken(token).GetAsync("/info/usuario"), HttpStatusCode.Unauthorized, "NO_AUTORIZADO");

    [Theory]
    [InlineData("Inactivo")]
    [InlineData("SinRegistro")]
    public async Task SinRegistroActivoNoHayRolNiAcceso(string quien)
    {
        var cliente = fabrica.Cliente(quien);
        Assert.Null(Texto(await Ok(await cliente.GetAsync("/info/usuario")), "rol"));
        await Error(await cliente.GetAsync("/catalogos"), HttpStatusCode.Forbidden, "NO_AUTORIZADO");
    }

    [Fact]
    public async Task LosEncabezadosDeSisegNoOtorganPermisos()
    {
        var cliente = fabrica.Cliente("Lector");
        cliente.DefaultRequestHeaders.Add("cve-rol", "1");
        cliente.DefaultRequestHeaders.Add("cvearea", "1");
        Assert.Equal("lector", Texto(await Ok(await cliente.GetAsync("/info/usuario")), "rol"));
        await Error(await cliente.GetAsync("/usuarios"), HttpStatusCode.Forbidden, "NO_AUTORIZADO");
    }

    [Fact]
    public async Task TiSoloAlcanzaLaGestionDeUsuarios()
    {
        string[] permitidas = ["/info/usuario", "/usuarios", "/usuarios/{id}", "/bitacora-accesos", "/salud", "/siseg-simulado/jwt", "/siseg-simulado/jwt/refrescar"];
        var rutas = fabrica.Services.GetServices<EndpointDataSource>().SelectMany(f => f.Endpoints).OfType<RouteEndpoint>().ToList();
        var revisadas = 0;
        foreach (var ruta in rutas)
        {
            var patron = "/" + ruta.RoutePattern.RawText!.Trim('/');
            if (permitidas.Contains(patron)) continue;
            var metodo = ruta.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods[0];
            var url = patron.Replace("{anio:int}", "2030").Replace("{fecha}", "2030-01-02");
            var respuesta = await Ti.SendAsync(new HttpRequestMessage(new HttpMethod(metodo), url));
            Assert.True(respuesta.StatusCode == HttpStatusCode.Forbidden, $"{metodo} {url}: {(int)respuesta.StatusCode}");
            revisadas++;
        }
        Assert.True(revisadas >= 8, $"Solo se revisaron {revisadas} rutas.");
    }

    [Fact]
    public async Task ElLectorNoGestionaUsuarios()
    {
        var lector = fabrica.Cliente("Lector");
        await Error(await lector.GetAsync("/usuarios"), HttpStatusCode.Forbidden, "NO_AUTORIZADO");
        await Error(await lector.GetAsync("/bitacora-accesos"), HttpStatusCode.Forbidden, "NO_AUTORIZADO");
        await Error(await lector.PostAsJsonAsync("/usuarios", new { }), HttpStatusCode.Forbidden, "NO_AUTORIZADO");
        await Error(await lector.PutAsJsonAsync("/usuarios/usuario-2", new { version = 1, rol = "administrador" }), HttpStatusCode.Forbidden, "NO_AUTORIZADO");
    }

    [Fact]
    public async Task UnAltaYUnaBajaSurtenEfectoDeInmediato()
    {
        var expediente = Nuevo();
        var persona = fabrica.ConExpediente(expediente);
        Assert.Null(Texto(await Ok(await persona.GetAsync("/info/usuario")), "rol"));

        var usuario = await Ok(await Registrar(expediente));
        Assert.Equal("lector", Texto(await Ok(await persona.GetAsync("/info/usuario")), "rol"));
        await Ok(await persona.GetAsync("/sesiones"));

        usuario = await Ok(await Editar(Ti, usuario, new { version = Version(usuario), activo = false }));
        await Error(await persona.GetAsync("/sesiones"), HttpStatusCode.Forbidden, "NO_AUTORIZADO");

        await Ok(await Editar(Ti, usuario, new { version = Version(usuario), activo = true, rol = "administrador" }));
        Assert.Equal("administrador", Texto(await Ok(await persona.GetAsync("/info/usuario")), "rol"));
    }

    [Fact]
    public async Task UnAdministradorNombraAdministradoresYLaBitacoraLoRegistra()
    {
        var expediente = Nuevo();
        var admin = fabrica.Cliente("Administrador");
        var usuario = await Ok(await admin.PostAsJsonAsync("/usuarios", new { expediente, nombre = "Nueva", rol = "lector" }));
        Assert.Equal("usuario-1", Texto(usuario, "creadoPor"));
        await Ok(await Editar(admin, usuario, new { version = 1, nombre = "Nueva B", rol = "administrador" }));

        var eventos = (await Ok(await admin.GetAsync("/bitacora-accesos"))).EnumerateArray()
            .Where(e => e.GetProperty("expediente").GetInt32() == expediente).ToList();
        Assert.Equal(["rol-cambiado", "editado", "registrado"], eventos.Select(e => Texto(e, "accion")));
        Assert.Equal("lector", Texto(eventos[0].GetProperty("antes"), "rol"));
        Assert.Equal("administrador", Texto(eventos[0].GetProperty("despues"), "rol"));
        Assert.Equal("usuario-1", Texto(eventos[0], "autorId"));
        Assert.Equal(JsonValueKind.Null, eventos[2].GetProperty("antes").ValueKind);
    }

    [Fact]
    public async Task RechazaDuplicadosConflictosYDatosInvalidos()
    {
        var (a, b) = (Nuevo(), Nuevo());
        var usuario = await Ok(await Registrar(a, correo: $"u{a}@oaj.mx"));
        await Error(await Registrar(a), HttpStatusCode.Conflict, "DUPLICADO");
        await Error(await Registrar(b, correo: $"U{a}@oaj.mx"), HttpStatusCode.Conflict, "DUPLICADO");
        await Error(await Registrar(FabricaApi.ExpedienteTi), HttpStatusCode.BadRequest, "VALIDACION");
        await Error(await Registrar(b, rol: "administrador-ti"), HttpStatusCode.BadRequest, "VALIDACION");
        await Error(await Editar(Ti, usuario, new { version = 7, nombre = "X" }), HttpStatusCode.Conflict, "CONFLICTO");
        await Error(await Editar(Ti, usuario, new { nombre = "X" }), HttpStatusCode.Conflict, "CONFLICTO");
        await Error(await Ti.PutAsJsonAsync("/usuarios/no-existe", new { version = 1 }), HttpStatusCode.NotFound, "NO_ENCONTRADO");
        Assert.Equal(1, Version(await Ok(await Editar(Ti, usuario, new { version = 1 }))));
    }

    [Fact]
    public async Task NadieCambiaSuPropioRol()
    {
        var expediente = Nuevo();
        var usuario = await Ok(await Registrar(expediente, "administrador"));
        var propio = fabrica.ConExpediente(expediente);
        await Error(await Editar(propio, usuario, new { version = 1, rol = "lector" }), HttpStatusCode.Conflict, "USUARIO_PROPIO");
        await Error(await Editar(propio, usuario, new { version = 1, activo = false }), HttpStatusCode.Conflict, "USUARIO_PROPIO");
        await Ok(await Editar(propio, usuario, new { version = 1, nombre = "Mi nombre" }));
    }

    [Fact]
    public async Task NiTiPuedeQuitarAlUltimoAdministrador()
    {
        foreach (var u in (await Administradores()).Where(u => Texto(u, "id") != "usuario-1"))
        {
            await Ok(await Editar(Ti, u, new { version = Version(u), activo = false }));
        }
        var ultimo = Assert.Single(await Administradores());
        await Error(await Editar(Ti, ultimo, new { version = Version(ultimo), activo = false }), HttpStatusCode.Conflict, "ULTIMO_ADMINISTRADOR");
        await Error(await Editar(Ti, ultimo, new { version = Version(ultimo), rol = "lector" }), HttpStatusCode.Conflict, "ULTIMO_ADMINISTRADOR");
    }

    [Fact]
    public async Task DosBajasSimultaneasNoDejanElSistemaSinAdministradores()
    {
        for (var intento = 0; intento < 5; intento++)
        {
            foreach (var u in (await Administradores()).Where(u => Texto(u, "id") != "usuario-1"))
            {
                await Ok(await Editar(Ti, u, new { version = Version(u), activo = false }));
            }
            await Ok(await Registrar(Nuevo(), "administrador"));
            var dos = await Administradores();
            Assert.Equal(2, dos.Count);

            var respuestas = await Task.WhenAll(dos.Select(u => Editar(Ti, u, new { version = Version(u), activo = false })));
            Assert.All(respuestas, r => Assert.True(
                r.StatusCode is HttpStatusCode.OK or HttpStatusCode.Conflict, ((int)r.StatusCode).ToString()));
            Assert.NotEmpty(await Administradores());

            var base1 = (await Ok(await Ti.GetAsync("/usuarios"))).EnumerateArray().Single(u => Texto(u, "id") == "usuario-1");
            await Ok(await Editar(Ti, base1, new { version = Version(base1), activo = true }));
        }
    }

    [Fact]
    public async Task ElSisegSimuladoIniciaYRenuevaSesion()
    {
        var anonimo = fabrica.Cliente(null);
        await Error(await anonimo.PostAsJsonAsync("/siseg-simulado/jwt", new { usuario = "abc", clave = "x" }), HttpStatusCode.BadRequest, "VALIDACION");
        var token = (await Ok(await anonimo.PostAsJsonAsync("/siseg-simulado/jwt", new { Usuario = "1002", Clave = "x" }))).GetString()!;
        var nuevo = (await Ok(await anonimo.PostAsJsonAsync("/siseg-simulado/jwt/refrescar", new { Token = token }))).GetString()!;
        Assert.Equal("lector", Texto(await Ok(await fabrica.ConToken(nuevo).GetAsync("/info/usuario")), "rol"));
        await Error(await anonimo.PostAsJsonAsync("/siseg-simulado/jwt/refrescar", new { Token = "x" }), HttpStatusCode.Forbidden, "NO_AUTORIZADO");
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("QA")]
    public void ElSimuladoNoArrancaFueraDeDesarrollo(string ambiente)
    {
        using var otra = fabrica.WithWebHostBuilder(b => b.UseEnvironment(ambiente));
        Assert.Throws<InvalidOperationException>(() => otra.CreateClient());
    }

    [Fact]
    public void SisegRealExigeHttpsEnProduccion()
    {
        using var otra = fabrica.WithWebHostBuilder(b => b.UseEnvironment("Production")
            .UseSetting("Siseg:Modo", "real").UseSetting("SisegSettings:UrlValidacion", "http://siseg.local/"));
        Assert.Throws<InvalidOperationException>(() => otra.CreateClient());
    }

    [Fact]
    public async Task ConSisegRealSinServicioNadieEntraYNoExisteElSimulado()
    {
        using var otra = fabrica.WithWebHostBuilder(b => b
            .UseSetting("Siseg:Modo", "real")
            .UseSetting("SisegSettings:UrlValidacion", "http://127.0.0.1:1/")
            .UseSetting("Settings:CveSistema", "0").UseSetting("Settings:CveModulo", "0"));
        foreach (var token in new[] { "basura", SisegSimulado.Emitir(FabricaApi.ExpedienteAdministrador) })
        {
            var cliente = otra.CreateClient();
            cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var respuesta = await cliente.GetAsync("/sesiones");
            Assert.True(respuesta.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.InternalServerError,
                ((int)respuesta.StatusCode).ToString());
        }
        Assert.Equal(HttpStatusCode.NotFound, (await otra.CreateClient().PostAsJsonAsync("/siseg-simulado/jwt", new { })).StatusCode);
    }

    private async Task<List<JsonElement>> Administradores() =>
        [.. (await Ok(await Ti.GetAsync("/usuarios"))).EnumerateArray()
            .Where(u => Texto(u, "rol") == "administrador" && u.GetProperty("activo").GetBoolean())];
}
