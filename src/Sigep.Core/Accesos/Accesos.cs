namespace Sigep.Core.Accesos;

public static class Roles
{
    public const string AdministradorTi = "administrador-ti";
    public const string Administrador = "administrador";
    public const string Lector = "lector";
}

public sealed record DatosUsuario(int Expediente, string Nombre, string? Correo, string Rol, bool Activo);

public sealed record CambiosUsuario(string? Nombre = null, string? Correo = null, string? Rol = null, bool? Activo = null);

public sealed record CambioAcceso(
    string Accion,
    IReadOnlyDictionary<string, object?>? Antes,
    IReadOnlyDictionary<string, object?> Despues);
