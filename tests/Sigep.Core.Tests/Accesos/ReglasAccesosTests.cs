using Sigep.Core.Accesos;

namespace Sigep.Core.Tests.Accesos;

public class ReglasAccesosTests
{
    private static readonly DatosUsuario Admin = new(100, "Ana", "ana@oaj.mx", Roles.Administrador, true);
    private static readonly DatosUsuario Lector = Admin with { Rol = Roles.Lector };

    private static string Codigo(Action accion) => Assert.Throws<ReglaException>(accion).Codigo;

    [Theory]
    [InlineData(null, "Ana", null, "lector")]
    [InlineData(0, "Ana", null, "lector")]
    [InlineData(-5, "Ana", null, "lector")]
    [InlineData(7, "Ana", null, "lector")]
    [InlineData(100, "  ", null, "lector")]
    [InlineData(100, "Ana", "sin-arroba", "lector")]
    [InlineData(100, "Ana", "Ana <ana@oaj.mx>", "lector")]
    [InlineData(100, "Ana", null, "administrador-ti")]
    [InlineData(100, "Ana", null, null)]
    public void RechazaDatosInvalidos(int? expediente, string? nombre, string? correo, string? rol) =>
        Assert.Equal("VALIDACION", Codigo(() => ReglasAccesos.ValidarNuevo(expediente, nombre, correo, rol, [7])));

    [Fact]
    public void NormalizaElUsuarioNuevo() => Assert.Equal(
        new DatosUsuario(100, "Ana", "ana@oaj.mx", "lector", true),
        ReglasAccesos.ValidarNuevo(100, " Ana ", " ANA@oaj.mx ", "lector", []));

    [Fact]
    public void RechazaUnNombreDemasiadoLargo() =>
        Assert.Equal("VALIDACION", Codigo(() => ReglasAccesos.ValidarNuevo(1, new string('a', 201), null, "lector", [])));

    [Fact]
    public void LoQueNoSeEnviaNoCambiaYElCorreoVacioSeQuita()
    {
        Assert.Equal(Admin, ReglasAccesos.Aplicar(Admin, new CambiosUsuario()));
        Assert.Null(ReglasAccesos.Aplicar(Admin, new CambiosUsuario(Correo: "")).Correo);
    }

    [Fact]
    public void NadieCambiaSuRolNiSeDesactiva()
    {
        Assert.Equal("USUARIO_PROPIO", Codigo(() => ReglasAccesos.ValidarCambio(Admin, Lector, true, true)));
        Assert.Equal("USUARIO_PROPIO", Codigo(() => ReglasAccesos.ValidarCambio(Admin, Admin with { Activo = false }, true, true)));
        ReglasAccesos.ValidarCambio(Admin, Admin with { Nombre = "Otro" }, true, false);
    }

    [Fact]
    public void SiempreQuedaUnAdministradorActivo()
    {
        Assert.Equal("ULTIMO_ADMINISTRADOR", Codigo(() => ReglasAccesos.ValidarCambio(Admin, Lector, false, false)));
        Assert.Equal("ULTIMO_ADMINISTRADOR", Codigo(() => ReglasAccesos.ValidarCambio(Admin, Admin with { Activo = false }, false, false)));
        ReglasAccesos.ValidarCambio(Admin, Lector, false, true);
        ReglasAccesos.ValidarCambio(Lector, Lector with { Activo = false }, false, false);
    }

    [Fact]
    public void UnEventoPorCadaAccion()
    {
        var nuevo = new DatosUsuario(100, "Ana B", null, Roles.Lector, false);
        var cambios = ReglasAccesos.Cambios(Admin, nuevo);
        Assert.Equal(["editado", "rol-cambiado", "desactivado"], cambios.Select(c => c.Accion));
        Assert.Equal(["nombre", "correo"], cambios[0].Despues.Keys);
        Assert.Empty(ReglasAccesos.Cambios(Admin, Admin));
        Assert.Equal("reactivado", ReglasAccesos.Cambios(nuevo, nuevo with { Activo = true }).Single().Accion);
    }
}
