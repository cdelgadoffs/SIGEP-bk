namespace Sigep.Data.Entidades;

public sealed class CatalogoFila
{
    public required string Catalogo { get; set; }
    public required string Id { get; set; }
    public int Orden { get; set; }
    public required string Datos { get; set; }
}
