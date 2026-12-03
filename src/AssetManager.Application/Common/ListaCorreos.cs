using System.ComponentModel.DataAnnotations;

namespace AssetManager.Application.Common;

/// <summary>Utilidades para la lista de correos destinatarios (separada por ';' o ',').</summary>
public static class ListaCorreos
{
    public static IReadOnlyList<string> Separar(string? lista) =>
        (lista ?? string.Empty)
            .Split([';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    public static bool TodosValidos(string? lista)
    {
        var correo = new EmailAddressAttribute();
        return Separar(lista).All(correo.IsValid);
    }
}
