using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Sigep.Core;

namespace Sigep.Api.Autenticacion;

public sealed record CredencialesSiseg(string? Usuario, string? Clave);

public sealed record RefrescoSiseg(string? Token);

public sealed class SisegSimulado : IProveedorIdentidad
{
    public const string NombreEsquema = "SisegSimulado";
    private const string Emisor = "siseg-simulado";
    private static readonly SymmetricSecurityKey Llave = new(RandomNumberGenerator.GetBytes(32));

    private static readonly TokenValidationParameters Parametros = new()
    {
        ValidIssuer = Emisor,
        ValidAudience = Emisor,
        IssuerSigningKey = Llave,
    };

    public string Esquema => NombreEsquema;

    public Identidad? Obtener(HttpContext contexto) => Expediente(contexto.User.FindFirstValue("expediente")) is { } expediente
        ? Identidad.Siseg(expediente, contexto.User.FindFirstValue("name") ?? "", "")
        : null;

    public static void Agregar(AuthenticationBuilder autenticacion, WebApplicationBuilder builder)
    {
        if (!builder.Environment.IsDevelopment() && !builder.Environment.IsEnvironment("Pruebas"))
        {
            throw new InvalidOperationException("El SISEG simulado solo se permite en desarrollo y pruebas.");
        }
        builder.Services.AddSingleton<SisegSimulado>();
        builder.Services.AddSingleton<IProveedorIdentidad>(s => s.GetRequiredService<SisegSimulado>());
        autenticacion.AddJwtBearer(NombreEsquema, opciones =>
        {
            opciones.MapInboundClaims = false;
            opciones.TokenValidationParameters = Parametros;
        });
    }

    public static string Emitir(int expediente) => new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
    {
        Issuer = Emisor,
        Audience = Emisor,
        Expires = DateTime.UtcNow.AddHours(3),
        Claims = new Dictionary<string, object>
        {
            ["expediente"] = expediente.ToString(CultureInfo.InvariantCulture),
            ["name"] = $"Expediente {expediente}",
        },
        SigningCredentials = new SigningCredentials(Llave, SecurityAlgorithms.HmacSha256),
    });

    public static string IniciarSesion(CredencialesSiseg? credenciales)
    {
        if (Expediente(credenciales?.Usuario) is not { } expediente || string.IsNullOrEmpty(credenciales?.Clave))
        {
            throw new ReglaException("VALIDACION", "Usuario o contraseña incorrectos.");
        }
        return Emitir(expediente);
    }

    public static async Task<string> RefrescarAsync(RefrescoSiseg? solicitud)
    {
        var resultado = await new JsonWebTokenHandler().ValidateTokenAsync(solicitud?.Token ?? "", Parametros);
        var expediente = resultado.IsValid ? Expediente(resultado.ClaimsIdentity.FindFirst("expediente")?.Value) : null;
        return Emitir(expediente ?? throw new ReglaException("NO_AUTORIZADO", "La sesión terminó. Inicia sesión de nuevo."));
    }

    private static int? Expediente(string? texto) =>
        int.TryParse(texto, NumberStyles.None, CultureInfo.InvariantCulture, out var e) && e > 0 ? e : null;
}
