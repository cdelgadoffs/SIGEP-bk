using Microsoft.EntityFrameworkCore;
using Sigep.Api.Autenticacion;
using Sigep.Api.Calendarios;
using Sigep.Api.Sesiones;
using Sigep.Api.Comun;
using Sigep.Api.Endpoints;
using Sigep.Api.Usuarios;
using Sigep.Data;
using Sigep.Data.Semillas;

var builder = WebApplication.CreateBuilder(args);

var conexion = builder.Configuration.GetConnectionString("Sigep")
    ?? throw new InvalidOperationException("Falta la cadena de conexión 'Sigep'.");

builder.Services.AddDbContext<SigepDbContext>(opciones => opciones
    .UseSqlServer(conexion, sql => sql.UseCompatibilityLevel(170))
    .UseSeeding((contexto, _) => SemillaCatalogos.Aplicar(contexto))
    .UseAsyncSeeding((contexto, _, cancelacion) => SemillaCatalogos.AplicarAsync(contexto, cancelacion)));

builder.Services.AddHealthChecks().AddDbContextCheck<SigepDbContext>("baseDeDatos");
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<RelojServidor>();
builder.Services.AddScoped<ServicioSesiones>();
builder.Services.AddScoped<ServicioCalendario>();
builder.Services.AddScoped<ServicioUsuarios>();
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = true);
builder.AgregarAutenticacion();

var origenes = builder.Configuration.GetSection("Cors:Origenes").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(origenes).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.UsarManejoDeErrores();
app.UseCors();
app.UseAuthentication();
app.UseMiddleware<ResolucionUsuario>();
app.UseAuthorization();

app.MapHealthChecks("/salud");

app.MapearUsuario();
app.MapearUsuarios();
app.MapearSisegSimulado();

var api = app.MapGroup("").RequireAuthorization(ConfiguracionAutenticacion.PoliticaUsuario);
api.MapearCatalogos();
api.MapearSesiones();
api.MapearCalendarios();

app.Run();

public partial class Program;
