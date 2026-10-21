using Sigep.Core.Comun;

namespace Sigep.Core.Tests.Comun;

public class FechasTests
{
    [Theory]
    [InlineData("2026-10-07", "7 de octubre de 2026")]
    [InlineData("2026-01-01", "1 de enero de 2026")]
    [InlineData("2026-12-31", "31 de diciembre de 2026")]
    public void FechaLargaEnEspanolSinDependerDelServidor(string iso, string esperado)
    {
        Assert.Equal(esperado, Fechas.FechaLarga(DateOnly.Parse(iso)));
    }
}
