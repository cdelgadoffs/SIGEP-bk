using CJF.SISEG.JWT;
using CJF.SISEG.JWT.Model;
using Microsoft.AspNetCore.Authentication;

namespace Sigep.Api.Autenticacion;

public sealed class SisegInstitucional(SecurityContext seguridad) : IProveedorIdentidad
{
    public const string NombreEsquema = SisegAuthenticationSchemeOptions.DefaultScemeName;

    public string Esquema => NombreEsquema;

    public Identidad? Obtener(HttpContext contexto)
    {
        if (seguridad.GetExpediente() is not { } expediente) return null;
        var datos = seguridad.GetUserData();
        var nombre = datos is null ? "" : $"{datos.Nombre} {datos.PrimerApellido} {datos.SegundoApellido}".Trim();
        return Identidad.Siseg(expediente, nombre, "");
    }

    public static void Agregar(AuthenticationBuilder autenticacion, WebApplicationBuilder builder)
    {
        var seccion = builder.Configuration.GetSection("SisegSettings");
        var url = seccion["UrlValidacion"];
        if (string.IsNullOrWhiteSpace(url)) throw new InvalidOperationException("Falta SisegSettings:UrlValidacion.");
        if (builder.Environment.IsProduction() && !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("SisegSettings:UrlValidacion debe usar HTTPS en producción.");
        }
        builder.Services.Configure<SisegSettings>(seccion);
        builder.Services.AddMemoryCache();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddSingleton<CacheAuthenticationUtil>();
        builder.Services.AddSingleton<SecurityContext>();
        builder.Services.AddSingleton<IProveedorIdentidad, SisegInstitucional>();
        autenticacion.AddScheme<SisegAuthenticationSchemeOptions, SisegAuthenticationHandler>(NombreEsquema, _ => { });
    }
}
