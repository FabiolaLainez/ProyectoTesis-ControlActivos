using System.Text.Encodings.Web;
using System.Text.Json;

namespace AssetManager.Application.Common;

public static class JsonLegible
{
    private static readonly JsonSerializerOptions Opciones = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>Convierte un JSON compacto en un JSON indentado y legible. Si no es JSON válido lo devuelve tal cual.</summary>
    public static string? Formatear(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            using var documento = JsonDocument.Parse(json);
            return JsonSerializer.Serialize(documento.RootElement, Opciones);
        }
        catch (JsonException)
        {
            return json;
        }
    }
}
