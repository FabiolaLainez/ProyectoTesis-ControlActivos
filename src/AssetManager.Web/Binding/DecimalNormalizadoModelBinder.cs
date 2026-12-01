using AssetManager.Application.Common;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace AssetManager.Web.Binding;

/// <summary>
/// Enlaza importes capturados con formato libre («10,000.50», «10.000,50»
/// o «10000.5») en lugar de depender de la configuración regional del
/// navegador, que en español interpreta la coma como decimal.
/// </summary>
public sealed class DecimalNormalizadoModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var valor = context.ValueProvider.GetValue(context.ModelName);

        if (valor == ValueProviderResult.None)
        {
            return Task.CompletedTask;
        }

        context.ModelState.SetModelValue(context.ModelName, valor);

        var texto = valor.FirstValue;

        if (string.IsNullOrWhiteSpace(texto))
        {
            // El validador decide si el campo es obligatorio.
            context.Result = ModelBindingResult.Success(null);
            return Task.CompletedTask;
        }

        if (NumeroNormalizador.TryParse(texto, out var numero))
        {
            context.Result = ModelBindingResult.Success(numero);
            return Task.CompletedTask;
        }

        context.ModelState.AddModelError(context.ModelName, "Ingrese un importe válido.");
        context.Result = ModelBindingResult.Failed();

        return Task.CompletedTask;
    }
}
