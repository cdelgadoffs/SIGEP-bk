using System.Net.Mail;

namespace Sigep.Core.Accesos;

public static class ReglasAccesos
{
    public const int MaximoNombre = 200;
    public const int MaximoCorreo = 254;

    public static DatosUsuario ValidarNuevo(
        int? expediente, string? nombre, string? correo, string? rol, IEnumerable<int> expedientesTi)
    {
        if (expediente is not > 0) throw Validacion("El expediente debe ser un número positivo.");
        if (expedientesTi.Contains(expediente.Value))
        {
            throw Validacion("Ese expediente pertenece a la administración de TI.");
        }
        return new DatosUsuario(expediente.Value, Nombre(nombre), Correo(correo), Rol(rol), Activo: true);
    }

    public static DatosUsuario Aplicar(DatosUsuario actual, CambiosUsuario cambios) => actual with
    {
        Nombre = cambios.Nombre is null ? actual.Nombre : Nombre(cambios.Nombre),
        Correo = cambios.Correo is null ? actual.Correo : Correo(cambios.Correo),
        Rol = cambios.Rol is null ? actual.Rol : Rol(cambios.Rol),
        Activo = cambios.Activo ?? actual.Activo,
    };

    public static void ValidarCambio(DatosUsuario actual, DatosUsuario nuevo, bool esPropio, bool hayOtroAdministradorActivo)
    {
        if (esPropio && (actual.Rol != nuevo.Rol || actual.Activo != nuevo.Activo))
        {
            throw new ReglaException("USUARIO_PROPIO", "No puedes cambiar tu propio rol ni desactivarte.");
        }
        if (EsAdministradorActivo(actual) && !EsAdministradorActivo(nuevo) && !hayOtroAdministradorActivo)
        {
            throw new ReglaException("ULTIMO_ADMINISTRADOR", "Es el último administrador activo. Registra antes a otro administrador.");
        }
    }

    public static CambioAcceso Registro(DatosUsuario nuevo) => new("registrado", null, new Dictionary<string, object?>
    {
        ["nombre"] = nuevo.Nombre,
        ["correo"] = nuevo.Correo,
        ["rol"] = nuevo.Rol,
    });

    public static IReadOnlyList<CambioAcceso> Cambios(DatosUsuario actual, DatosUsuario nuevo)
    {
        var cambios = new List<CambioAcceso>();
        var antes = new Dictionary<string, object?>();
        var despues = new Dictionary<string, object?>();
        if (actual.Nombre != nuevo.Nombre) (antes["nombre"], despues["nombre"]) = (actual.Nombre, nuevo.Nombre);
        if (actual.Correo != nuevo.Correo) (antes["correo"], despues["correo"]) = (actual.Correo, nuevo.Correo);
        if (despues.Count > 0) cambios.Add(new CambioAcceso("editado", antes, despues));
        if (actual.Rol != nuevo.Rol) cambios.Add(Uno("rol-cambiado", "rol", actual.Rol, nuevo.Rol));
        if (actual.Activo != nuevo.Activo)
        {
            cambios.Add(Uno(nuevo.Activo ? "reactivado" : "desactivado", "activo", actual.Activo, nuevo.Activo));
        }
        return cambios;
    }

    private static CambioAcceso Uno(string accion, string campo, object antes, object despues) => new(
        accion, new Dictionary<string, object?> { [campo] = antes }, new Dictionary<string, object?> { [campo] = despues });

    private static bool EsAdministradorActivo(DatosUsuario u) => u is { Rol: Roles.Administrador, Activo: true };

    private static string Nombre(string? valor)
    {
        var nombre = valor?.Trim() ?? "";
        if (nombre.Length is 0 or > MaximoNombre)
        {
            throw Validacion($"El nombre es obligatorio y admite hasta {MaximoNombre} caracteres.");
        }
        return nombre;
    }

    private static string? Correo(string? valor)
    {
        var correo = valor?.Trim().ToLowerInvariant() ?? "";
        if (correo.Length == 0) return null;
        if (correo.Length > MaximoCorreo || !MailAddress.TryCreate(correo, out var direccion) || direccion.Address != correo)
        {
            throw Validacion("El correo no tiene un formato válido.");
        }
        return correo;
    }

    private static string Rol(string? valor) => valor is Roles.Administrador or Roles.Lector
        ? valor
        : throw Validacion("El rol debe ser administrador o lector.");

    private static ReglaException Validacion(string mensaje) => new("VALIDACION", mensaje);
}
