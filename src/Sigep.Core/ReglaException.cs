namespace Sigep.Core;

public sealed class ReglaException(string codigo, string mensaje) : Exception(mensaje)
{
    public string Codigo { get; } = codigo;
}
