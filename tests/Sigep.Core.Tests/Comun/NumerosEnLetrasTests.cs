using Sigep.Core.Comun;

namespace Sigep.Core.Tests.Comun;

public class NumerosEnLetrasTests
{
    [Theory]
    [InlineData(0, "cero")]
    [InlineData(1, "uno")]
    [InlineData(16, "dieciséis")]
    [InlineData(22, "veintidós")]
    [InlineData(23, "veintitrés")]
    [InlineData(30, "treinta")]
    [InlineData(31, "treinta y uno")]
    [InlineData(100, "cien")]
    [InlineData(101, "ciento uno")]
    [InlineData(555, "quinientos cincuenta y cinco")]
    [InlineData(1000, "mil")]
    [InlineData(2026, "dos mil veintiséis")]
    public void EscribeElNumeroEnLetras(int numero, string esperado)
    {
        Assert.Equal(esperado, NumerosEnLetras.Convertir(numero));
    }

    [Fact]
    public void RechazaNegativos()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NumerosEnLetras.Convertir(-1));
    }

    [Fact]
    public void FechaEnLetras()
    {
        Assert.Equal("catorce de octubre de dos mil veintiséis", Fechas.FechaEnLetras(new DateOnly(2026, 10, 14)));
    }
}
