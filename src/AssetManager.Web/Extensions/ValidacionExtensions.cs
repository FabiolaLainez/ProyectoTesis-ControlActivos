using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace AssetManager.Web.Extensions;

public static class ValidacionExtensions
{
    /// <summary>
    /// Ejecuta un validador FluentValidation y agrega sus errores a ModelState.
    /// Devuelve true cuando el modelo es válido.
    /// </summary>
    /// <param name="controller">Controlador que recibe los errores en su ModelState.</param>
    /// <param name="validador">Validador FluentValidation del modelo.</param>
    /// <param name="modelo">Modelo a validar.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <param name="prefijo">
    /// Prefijo del DTO en la vista, cuando está anidado (p. ej. <c>Usuario</c> en
    /// <c>asp-for="Usuario.Email"</c>), para que cada mensaje llegue al campo correcto.
    /// </param>
    public static async Task<bool> ValidarAsync<T>(
        this Controller controller,
        IValidator<T> validador,
        T modelo,
        CancellationToken cancellationToken = default,
        string? prefijo = null)
    {
        var resultado = await validador.ValidateAsync(modelo, cancellationToken);

        foreach (var error in resultado.Errors)
        {
            var propiedad = string.IsNullOrWhiteSpace(error.PropertyName)
                ? string.Empty
                : string.IsNullOrWhiteSpace(prefijo)
                    ? error.PropertyName
                    : $"{prefijo}.{error.PropertyName}";

            controller.ModelState.AddModelError(propiedad, error.ErrorMessage);
        }

        return resultado.IsValid;
    }

    public static void AgregarErrores(
        this Controller controller,
        IReadOnlyList<string>? errores)
    {
        if (errores is null)
        {
            return;
        }

        foreach (var error in errores)
        {
            controller.ModelState.AddModelError(string.Empty, error);
        }
    }
}
