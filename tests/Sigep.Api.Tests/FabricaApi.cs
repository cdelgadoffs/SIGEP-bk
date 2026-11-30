using System.Net.Http.Headers;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Sigep.Api.Autenticacion;
using Sigep.Data;

namespace Sigep.Api.Tests;

public sealed class FabricaApi : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const int ExpedienteTi = 1;
    public const int ExpedienteAdministrador = 1001;
    public const int ExpedienteLector = 1002;
    public const int ExpedienteInactivo = 1003;
    public const int ExpedienteSinRegistro = 9999;
    public const string OidTi = "11111111-1111-1111-1111-111111111111";

    public static readonly DateTimeOffset Ahora = new(2026, 10, 22, 12, 0, 0, TimeSpan.FromHours(-6));

    private const string Tenant = "tenant-pruebas";
    private const string ClientId = "cliente-pruebas";
    private static readonly SymmetricSecurityKey LlaveEntra = new(RandomNumberGenerator.GetBytes(32));

    private static string Conexion =>
        Environment.GetEnvironmentVariable("SIGEP_PRUEBAS_CONEXION")
        ?? @"Server=(localdb)\MSSQLLocalDB;Database=Sigep_Pruebas;AttachDbFilename=D:\cdelgado\SIGEP-datos\Sigep_Pruebas.mdf;Trusted_Connection=True;TrustServerCertificate=True";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Pruebas");
        builder.UseSetting("ConnectionStrings:Sigep", Conexion);
        builder.UseSetting("Entra:TenantId", Tenant);
        builder.UseSetting("Entra:ClientId", ClientId);
        builder.UseSetting("Entra:Scope", "acceso");
        builder.UseSetting("Siseg:Modo", "simulado");
        builder.UseSetting("AdministracionTI:0:Clave", "ti-1");
        builder.UseSetting("AdministracionTI:0:Nombre", "Persona TI");
        builder.UseSetting("AdministracionTI:0:Oid", OidTi);
        builder.UseSetting("AdministracionTI:0:Expediente", ExpedienteTi.ToString());
        builder.ConfigureTestServices(servicios =>
        {
            servicios.AddSingleton<TimeProvider>(new RelojFijo(Ahora));
            servicios.PostConfigure<JwtBearerOptions>(EntraId.NombreEsquema, o =>
            {
                o.Configuration = new OpenIdConnectConfiguration();
                o.ConfigurationManager = null;
                o.TokenValidationParameters.IssuerSigningKey = LlaveEntra;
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
            ('2026-10-28', 'ordinaria', 0, NULL, 0, NULL, NULL, SYSDATETIMEOFFSET(), NULL, NULL, NULL);
            INSERT INTO Usuarios (Id, Expediente, Nombre, Correo, Rol, Activo, Version, CreadoEn, CreadoPor, ModificadoEn, ModificadoPor) VALUES
            ('usuario-1', 1001, 'Persona de Prueba', 'prueba@sigep.mx', 'administrador', 1, 1, SYSDATETIMEOFFSET(), 'ti:ti-1', SYSDATETIMEOFFSET(), 'ti:ti-1'),
            ('usuario-2', 1002, 'Persona Lectora', NULL, 'lector', 1, 1, SYSDATETIMEOFFSET(), 'ti:ti-1', SYSDATETIMEOFFSET(), 'ti:ti-1'),
            ('usuario-3', 1003, 'Persona Inactiva', NULL, 'administrador', 0, 1, SYSDATETIMEOFFSET(), 'ti:ti-1', SYSDATETIMEOFFSET(), 'ti:ti-1');
            """);
    }

    Task IAsyncLifetime.DisposeAsync() => Task.CompletedTask;

    public HttpClient Cliente(string? rol) => rol switch
    {
        null => CreateClient(),
        "TI" => ConExpediente(ExpedienteTi),
        "Administrador" => ConExpediente(ExpedienteAdministrador),
        "Lector" => ConExpediente(ExpedienteLector),
        "Inactivo" => ConExpediente(ExpedienteInactivo),
        "SinRegistro" => ConExpediente(ExpedienteSinRegistro),
        _ => throw new ArgumentOutOfRangeException(nameof(rol)),
    };

    public HttpClient ConExpediente(int expediente) => ConToken(SisegSimulado.Emitir(expediente));

    public HttpClient ConToken(string token)
    {
        var cliente = CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return cliente;
    }

    public static string TokenEntra(
        string oid, string scope = "acceso", string audiencia = ClientId, string tenant = Tenant, bool firmaValida = true) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = $"https://login.microsoftonline.com/{tenant}/v2.0",
            Audience = audiencia,
            Expires = DateTime.UtcNow.AddHours(1),
            Claims = new Dictionary<string, object>
            {
                ["oid"] = oid,
                ["name"] = "Cuenta de Entra",
                ["preferred_username"] = "ti@sigep.mx",
                ["scp"] = scope,
                ["roles"] = new[] { "Administrador" },
            },
            SigningCredentials = new SigningCredentials(
                firmaValida ? LlaveEntra : new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32)),
                SecurityAlgorithms.HmacSha256),
        });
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
