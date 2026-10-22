using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sigep.Data;

namespace Sigep.Api.Tests;

public sealed class FabricaApi : WebApplicationFactory<Program>, IAsyncLifetime
{
    public static readonly DateTimeOffset Ahora = new(2026, 10, 22, 12, 0, 0, TimeSpan.FromHours(-6));

    private static string Conexion =>
        Environment.GetEnvironmentVariable("SIGEP_PRUEBAS_CONEXION")
        ?? @"Server=(localdb)\MSSQLLocalDB;Database=Sigep_Pruebas;AttachDbFilename=D:\cdelgado\SIGEP-datos\Sigep_Pruebas.mdf;Trusted_Connection=True;TrustServerCertificate=True";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Pruebas");
        builder.UseSetting("ConnectionStrings:Sigep", Conexion);
        builder.UseSetting("Entra:Scope", "acceso");
        builder.ConfigureTestServices(servicios =>
        {
            servicios.AddSingleton<TimeProvider>(new RelojFijo(Ahora));
            servicios.AddAuthentication().AddScheme<AuthenticationSchemeOptions, AutenticacionPrueba>(AutenticacionPrueba.Esquema, null);
            servicios.PostConfigure<AuthenticationOptions>(o =>
            {
                o.DefaultScheme = AutenticacionPrueba.Esquema;
                o.DefaultAuthenticateScheme = AutenticacionPrueba.Esquema;
                o.DefaultChallengeScheme = AutenticacionPrueba.Esquema;
            });
        });
    }

    public async Task InitializeAsync()
    {
        using var alcance = Services.CreateScope();
        var db = alcance.ServiceProvider.GetRequiredService<SigepDbContext>();
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO Sesiones (Fecha, Tipo, Celebrada, CelebradaEn, ListaCerrada, HoraInicio, HoraFin, CreadaEn, NumeroAncla, ActaBloques, Asistentes) VALUES
            ('2026-10-07', 'ordinaria', 1, '2026-10-07T13:05:00-06:00', 1, '2026-10-07T11:00:00-06:00', '2026-10-07T13:05:00-06:00', SYSDATETIMEOFFSET(), 31, '{{"intro":{{"type":"doc"}}}}', '[{{"integranteId":"i1","nombre":"Ana","presente":true}}]'),
            ('2026-10-09', 'extraordinaria', 1, NULL, 1, NULL, NULL, SYSDATETIMEOFFSET(), NULL, NULL, NULL),
            ('2026-10-14', 'ordinaria', 0, NULL, 0, NULL, NULL, SYSDATETIMEOFFSET(), NULL, NULL, NULL),
            ('2026-10-22', 'ordinaria', 0, NULL, 1, '2026-10-22T11:00:00-06:00', NULL, SYSDATETIMEOFFSET(), NULL, NULL, NULL),
            ('2026-10-28', 'ordinaria', 0, NULL, 0, NULL, NULL, SYSDATETIMEOFFSET(), NULL, NULL, NULL)
            """);
    }

    Task IAsyncLifetime.DisposeAsync() => Task.CompletedTask;

    public HttpClient Cliente(string? rol, string scope = "acceso")
    {
        var cliente = CreateClient();
        if (rol is not null)
        {
            cliente.DefaultRequestHeaders.Add(AutenticacionPrueba.EncabezadoRol, rol);
            cliente.DefaultRequestHeaders.Add(AutenticacionPrueba.EncabezadoScope, scope);
        }
        return cliente;
    }
}

[CollectionDefinition(Nombre)]
public sealed class ColeccionApi : ICollectionFixture<FabricaApi>
{
    public const string Nombre = "Api";
}

public sealed class RelojFijo(DateTimeOffset ahora) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => ahora.ToUniversalTime();
}

public sealed class AutenticacionPrueba(
    IOptionsMonitor<AuthenticationSchemeOptions> opciones, ILoggerFactory registro, UrlEncoder codificador)
    : AuthenticationHandler<AuthenticationSchemeOptions>(opciones, registro, codificador)
{
    public const string Esquema = "Prueba";
    public const string EncabezadoRol = "X-Prueba-Rol";
    public const string EncabezadoScope = "X-Prueba-Scope";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(EncabezadoRol, out var rol))
            return Task.FromResult(AuthenticateResult.NoResult());

        var claims = new List<Claim>
        {
            new("oid", "usuario-1"),
            new("name", "Persona de Prueba"),
            new("preferred_username", "prueba@sigep.mx"),
            new("scp", Request.Headers[EncabezadoScope].ToString()),
        };
        if (rol != "ninguno") claims.Add(new Claim("roles", rol.ToString()));

        var identidad = new ClaimsIdentity(claims, Esquema, "name", "roles");
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identidad), Esquema)));
    }
}
