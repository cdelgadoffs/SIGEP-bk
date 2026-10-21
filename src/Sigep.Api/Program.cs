using Microsoft.EntityFrameworkCore;
using Sigep.Data;

var builder = WebApplication.CreateBuilder(args);

var conexion = builder.Configuration.GetConnectionString("Sigep")
    ?? throw new InvalidOperationException("Falta la cadena de conexión 'Sigep'.");

builder.Services.AddDbContext<SigepDbContext>(opciones =>
    opciones.UseSqlServer(conexion, sql => sql.UseCompatibilityLevel(170)));

builder.Services.AddHealthChecks().AddDbContextCheck<SigepDbContext>("baseDeDatos");

var app = builder.Build();

app.MapHealthChecks("/salud");

app.Run();
