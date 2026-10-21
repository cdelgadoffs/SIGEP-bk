using System.Globalization;

namespace Sigep.Core.Comun;

public static class Fechas
{
    private static readonly string[] Meses =
    [
        "enero", "febrero", "marzo", "abril", "mayo", "junio",
        "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre",
    ];

    public static string Mes(DateOnly fecha) => Meses[fecha.Month - 1];

    public static string FechaLarga(DateOnly fecha) => $"{fecha.Day} de {Mes(fecha)} de {fecha.Year}";

    public static string FechaEnLetras(DateOnly fecha) =>
        $"{NumerosEnLetras.Convertir(fecha.Day)} de {Mes(fecha)} de {NumerosEnLetras.Convertir(fecha.Year)}";

    public static string Iso(DateOnly fecha) => fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
