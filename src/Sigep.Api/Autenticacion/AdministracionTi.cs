namespace Sigep.Api.Autenticacion;

public sealed class PersonaTi
{
    public string Clave { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string? Oid { get; set; }
    public int? Expediente { get; set; }
}

public sealed class AdministracionTi
{
    private readonly IReadOnlyList<PersonaTi> _personas;

    public AdministracionTi(IEnumerable<PersonaTi> personas)
    {
        _personas = [.. personas];
        foreach (var p in _personas)
        {
            if (string.IsNullOrWhiteSpace(p.Clave) || string.IsNullOrWhiteSpace(p.Nombre))
            {
                throw new InvalidOperationException("AdministracionTI: cada persona necesita Clave y Nombre.");
            }
            if (string.IsNullOrWhiteSpace(p.Oid) && p.Expediente is not > 0)
            {
                throw new InvalidOperationException($"AdministracionTI: «{p.Clave}» necesita Oid o Expediente.");
            }
        }
        ExigirUnicos(_personas.Select(p => p.Clave), "Clave");
        ExigirUnicos(_personas.Where(p => !string.IsNullOrWhiteSpace(p.Oid)).Select(p => p.Oid!), "Oid");
        ExigirUnicos(_personas.Where(p => p.Expediente is not null).Select(p => p.Expediente!.Value.ToString()), "Expediente");
    }

    public int Total => _personas.Count;

    public IEnumerable<int> Expedientes => _personas.Where(p => p.Expediente is not null).Select(p => p.Expediente!.Value);

    public PersonaTi? Buscar(Identidad identidad) => _personas.FirstOrDefault(p => identidad.Origen == "entra"
        ? !string.IsNullOrWhiteSpace(p.Oid) && string.Equals(p.Oid, identidad.Oid, StringComparison.OrdinalIgnoreCase)
        : p.Expediente is not null && p.Expediente == identidad.Expediente);

    private static void ExigirUnicos(IEnumerable<string> valores, string campo)
    {
        if (valores.GroupBy(v => v, StringComparer.OrdinalIgnoreCase).Any(g => g.Count() > 1))
        {
            throw new InvalidOperationException($"AdministracionTI: {campo} repetido.");
        }
    }
}
