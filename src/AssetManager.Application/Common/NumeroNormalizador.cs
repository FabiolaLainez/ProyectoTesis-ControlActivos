using System.Globalization;

namespace AssetManager.Application.Common;

/// <summary>
/// Convierte importes capturados a mano en número. Acepta las dos
/// convenciones habituales: «10,000.50» (coma de miles y punto decimal) y
/// «10.000,50» (punto de miles y coma decimal), además de «10000.5».
/// </summary>
public static class NumeroNormalizador
{
    /// <summary>
    /// Intenta interpretar <paramref name="texto"/> como decimal. Devuelve
    /// <c>false</c> cuando está vacío o no contiene un número reconocible.
    /// </summary>
    public static bool TryParse(string? texto, out decimal valor)
    {
        valor = 0m;

        var limpio = (texto ?? string.Empty)
            .Trim()
            .Replace("\u00A0", string.Empty)
            .Replace(" ", string.Empty);

        if (limpio.Length == 0)
        {
            return false;
        }

        return decimal.TryParse(
            Normalizar(limpio),
            NumberStyles.Number,
            CultureInfo.InvariantCulture,
            out valor);
    }

    /// <summary>
    /// Deja el texto listo para analizarse con la cultura invariante: el
    /// último separador que aparece es el decimal y el resto agrupa miles.
    /// </summary>
    private static string Normalizar(string texto)
    {
        var punto = texto.LastIndexOf('.');
        var coma = texto.LastIndexOf(',');

        if (punto >= 0 && coma >= 0)
        {
            var esPuntoDecimal = punto > coma;
            var separadorDecimal = esPuntoDecimal ? "." : ",";
            var separadorGrupo = esPuntoDecimal ? "," : ".";

            return texto
                .Replace(separadorGrupo, string.Empty)
                .Replace(separadorDecimal, ".");
        }

        if (punto < 0 && coma < 0)
        {
            return texto;
        }

        var separador = punto >= 0 ? "." : ",";
        var partes = texto.Split(separador[0]);

        // Un solo separador con exactamente tres dígitos detrás (o varios
        // separadores iguales) indica miles: «10,000», «10.000», «1.234.567».
        var agrupaMiles = partes.Length > 2 || (partes.Length == 2 && partes[1].Length == 3);

        return agrupaMiles
            ? texto.Replace(separador, string.Empty)
            : texto.Replace(separador, ".");
    }
}
