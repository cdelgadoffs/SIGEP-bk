namespace Sigep.Core.Comun;

public static class NumerosEnLetras
{
    private static readonly string[] Unidades =
    [
        "", "uno", "dos", "tres", "cuatro", "cinco", "seis", "siete", "ocho", "nueve", "diez",
        "once", "doce", "trece", "catorce", "quince", "dieciséis", "diecisiete", "dieciocho", "diecinueve", "veinte",
        "veintiuno", "veintidós", "veintitrés", "veinticuatro", "veinticinco", "veintiséis", "veintisiete", "veintiocho", "veintinueve",
    ];

    private static readonly string[] Decenas =
        ["", "", "", "treinta", "cuarenta", "cincuenta", "sesenta", "setenta", "ochenta", "noventa"];

    private static readonly string[] Centenas =
        ["", "ciento", "doscientos", "trescientos", "cuatrocientos", "quinientos", "seiscientos", "setecientos", "ochocientos", "novecientos"];

    public static string Convertir(int numero)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(numero);
        if (numero == 0) return "cero";

        var partes = new List<string>();
        var miles = numero / 1000;
        var resto = numero % 1000;
        if (miles > 0) partes.Add(miles == 1 ? "mil" : $"{Convertir(miles)} mil");

        var centena = resto / 100;
        resto %= 100;
        if (centena > 0) partes.Add(centena == 1 && resto == 0 ? "cien" : Centenas[centena]);

        if (resto > 0)
        {
            partes.Add(resto < 30 ? Unidades[resto]
                : resto % 10 == 0 ? Decenas[resto / 10]
                : $"{Decenas[resto / 10]} y {Unidades[resto % 10]}");
        }
        return string.Join(' ', partes);
    }
}
