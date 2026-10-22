using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Sigep.Data.Entidades;

namespace Sigep.Data.Semillas;

public static class SemillaCatalogos
{
    public static IReadOnlyList<CatalogoFila> Filas()
    {
        using var flujo = typeof(SemillaCatalogos).Assembly
            .GetManifestResourceStream("Sigep.Data.Semillas.catalogos.json")
            ?? throw new InvalidOperationException("No se encontró la semilla de catálogos.");
        var raiz = JsonNode.Parse(flujo)!.AsObject();
        var filas = new List<CatalogoFila>();
        foreach (var (catalogo, items) in raiz)
        {
            var orden = 0;
            foreach (var item in items!.AsArray())
            {
                var datos = item!.DeepClone().AsObject();
                var id = datos["id"]!.GetValue<string>();
                datos.Remove("id");
                filas.Add(new CatalogoFila { Catalogo = catalogo, Id = id, Orden = ++orden, Datos = datos.ToJsonString() });
            }
        }
        return filas;
    }

    public static async Task AplicarAsync(DbContext contexto, CancellationToken cancelacion = default)
    {
        var catalogos = contexto.Set<CatalogoFila>();
        if (await catalogos.AnyAsync(cancelacion)) return;
        catalogos.AddRange(Filas());
        await contexto.SaveChangesAsync(cancelacion);
    }

    public static void Aplicar(DbContext contexto) => AplicarAsync(contexto).GetAwaiter().GetResult();
}
