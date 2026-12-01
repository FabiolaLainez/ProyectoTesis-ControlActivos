using AssetManager.Application.Dtos.Depreciacion;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace AssetManager.Web.Binding;

/// <summary>
/// Usa <see cref="DecimalNormalizadoModelBinder"/> para los importes de la
/// ficha de depreciación (valor de adquisición y valor residual), que se
/// capturan con formato libre; el resto de las propiedades conservan el
/// enlazador predeterminado.
/// </summary>
public sealed class DecimalNormalizadoModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var esImporteDeDepreciacion =
            context.Metadata.ContainerType == typeof(DepreciacionFormDto)
            && (context.Metadata.PropertyName == nameof(DepreciacionFormDto.ValorAdquisicion)
                || context.Metadata.PropertyName == nameof(DepreciacionFormDto.ValorResidual));

        return esImporteDeDepreciacion ? new DecimalNormalizadoModelBinder() : null;
    }
}
