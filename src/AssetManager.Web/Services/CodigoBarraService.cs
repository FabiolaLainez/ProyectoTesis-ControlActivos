using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using ZXing;
using ZXing.Common;

namespace AssetManager.Web.Services;

/// <summary>
/// Genera el código de barras Code 128 del código de inventario en formato SVG.
/// Se usa ZXing.Net solo para la matriz del código; el SVG se dibuja aquí para
/// evitar dependencias de ImageSharp o System.Drawing.
/// </summary>
public sealed class CodigoBarraService
{
    private const int Ancho = 520;
    private const int Alto = 120;
    private const int Margen = 12;
    private const int AltoTexto = 22;

    private static readonly Regex FormatoCodigo = new(
        "^[A-Za-z0-9-]{1,20}$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public bool EsCodigoValido(string? codigo) =>
        !string.IsNullOrWhiteSpace(codigo) && FormatoCodigo.IsMatch(codigo);

    public string? GenerarSvg(string? codigo)
    {
        if (!EsCodigoValido(codigo))
        {
            return null;
        }

        try
        {
            var escritor = new MultiFormatWriter();
            var pistas = new Dictionary<EncodeHintType, object>
            {
                [EncodeHintType.MARGIN] = Margen
            };

            var matriz = escritor.encode(codigo!, BarcodeFormat.CODE_128, Ancho, Alto, pistas);
            return Renderizar(matriz, codigo!);
        }
        catch (Exception ex) when (ex is WriterException or ArgumentException)
        {
            return null;
        }
    }

    private static string Renderizar(BitMatrix matriz, string codigo)
    {
        var ancho = matriz.Width;
        var alto = matriz.Height;
        var altoTotal = alto + AltoTexto;

        var svg = new StringBuilder();
        svg.Append("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"")
            .Append(ancho)
            .Append("\" height=\"")
            .Append(altoTotal)
            .Append("\" viewBox=\"0 0 ")
            .Append(ancho)
            .Append(' ')
            .Append(altoTotal)
            .Append("\" role=\"img\" aria-label=\"Código de barras Code 128\">");

        svg.Append("<rect width=\"100%\" height=\"100%\" fill=\"#ffffff\"/>");

        for (var x = 0; x < ancho; x++)
        {
            var tieneBarra = false;

            for (var y = 0; y < alto; y++)
            {
                if (matriz[x, y])
                {
                    tieneBarra = true;
                    break;
                }
            }

            if (tieneBarra)
            {
                svg.Append("<rect x=\"")
                    .Append(x)
                    .Append("\" y=\"0\" width=\"1\" height=\"")
                    .Append(alto)
                    .Append("\" fill=\"#000000\"/>");
            }
        }

        svg.Append("<text x=\"")
            .Append(ancho / 2)
            .Append("\" y=\"")
            .Append(alto + 16)
            .Append("\" text-anchor=\"middle\" font-family=\"monospace\" font-size=\"14\" fill=\"#000000\">")
            .Append(WebUtility.HtmlEncode(codigo))
            .Append("</text></svg>");

        return svg.ToString();
    }
}
