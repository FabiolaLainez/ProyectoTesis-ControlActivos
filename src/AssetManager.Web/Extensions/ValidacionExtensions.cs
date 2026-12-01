using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace AssetManager.Web.Extensions;

public static class ValidacionExtensions
{
    /// <summary>
    /// Ejecuta un validador FluentValidation y agrega sus errores a ModelState.
    /// Devuelve true cuando el modelo es válido.
    /// </summary>
    public static async Task<bool> ValidarAsync<T>(
        this Controller controller,
        IValidator<T> validador,
        T modelo,
        CancellationToken cancellationToken = default)
    {
        var resultado = await validador.ValidateAsync(modelo, cancellationToken);

        foreach (var error in resultado.Errors)
        {
            var propiedad = string.IsNullOrWhiteSpace(error.PropertyName)
                ? string.Empty
                : error.PropertyName;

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
