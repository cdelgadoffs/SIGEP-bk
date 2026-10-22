using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Sigep.Data;

namespace Sigep.Api.Endpoints;

public static class CatalogosEndpoints
{
    public static void MapearCatalogos(this RouteGroupBuilder grupo) =>
        grupo.MapGet("/catalogos", ListarCatalogos);

    private static async Task<IResult> ListarCatalogos(SigepDbContext db, CancellationToken cancelacion)
    {
        var filas = await db.Catalogos.AsNoTracking()
            .OrderBy(c => c.Catalogo).ThenBy(c => c.Orden)
            .ToListAsync(cancelacion);

        var resultado = new JsonObject();
        foreach (var grupo in filas.GroupBy(f => f.Catalogo))
        {
            var items = new JsonArray();
            foreach (var fila in grupo)
            {
                var item = new JsonObject { ["id"] = fila.Id };
                foreach (var (clave, valor) in JsonNode.Parse(fila.Datos)!.AsObject())
                    item[clave] = valor?.DeepClone();
                items.Add(item);
            }
            resultado[grupo.Key] = items;
        }
        return Results.Content(resultado.ToJsonString(), "application/json");
    }
}
