using AssetManager.Application.Calculos;
using AssetManager.Application.Dtos.Depreciacion;
using FluentValidation;

namespace AssetManager.Application.Validators;

/// <summary>Reglas del formulario de depreciación.</summary>
public sealed class DepreciacionValidator : AbstractValidator<DepreciacionFormDto>
{
    public DepreciacionValidator()
    {
        RuleFor(x => x.CodigoActivo)
            .NotEmpty().WithMessage("Seleccione un activo.");

        RuleFor(x => x.DescripcionActivo)
            .MaximumLength(200).WithMessage("La descripción del activo no puede superar los 200 caracteres.");

        RuleFor(x => x.ValorAdquisicion)
            .NotNull().WithMessage("El valor de adquisición es obligatorio.")
            .Must(valor => valor.HasValue
                && valor.Value >= 0
                && valor.Value <= 999999999.99m)
            .WithMessage("El valor de adquisición debe ser un monto válido.");

        RuleFor(x => x.ValorResidual)
            .Must(valor => !valor.HasValue || valor.Value >= 0)
            .WithMessage("El valor residual no puede ser negativo.")
            .Must((depreciacion, valor) => !valor.HasValue
                || !depreciacion.ValorAdquisicion.HasValue
                || valor.Value <= depreciacion.ValorAdquisicion.Value)
            .WithMessage("El valor residual no puede superar el valor de adquisición.");

        RuleFor(x => x.FechaInicioDepreciacion)
            .NotNull().WithMessage("La fecha de inicio de depreciación es obligatoria.");

        RuleFor(x => x.FechaFinalDepreciacion)
            .NotNull().WithMessage("La fecha final de depreciación es obligatoria.")
            .Must((depreciacion, fechaFinal) => fechaFinal is null
                || depreciacion.FechaInicioDepreciacion is null
                || fechaFinal.Value.Date > depreciacion.FechaInicioDepreciacion.Value.Date)
            .WithMessage("La fecha final de depreciación debe ser posterior a la fecha de inicio.");

        RuleFor(x => x.TasaDepreciacion)
            .InclusiveBetween(0.01m, 100m)
            .WithMessage("La tasa de depreciación debe estar entre 0.01% y 100%.");

        RuleFor(x => x.PorcentajeResidual)
            .InclusiveBetween(0m, 100m)
            .WithMessage("El porcentaje de residual debe estar entre 0% y 100%.");

        RuleFor(x => x.AniosVidaUtil)
            .NotNull().WithMessage("Los años de vida útil son obligatorios.")
            .Must(anios => anios is >= 1 and <= 100)
            .WithMessage("Los años de vida útil deben estar entre 1 y 100.");

        RuleFor(x => x.NumeroCompra)
            .MaximumLength(50).WithMessage("El número de compra no puede superar los 50 caracteres.");

        RuleFor(x => x.NombreProveedor)
            .MaximumLength(150).WithMessage("El nombre del proveedor no puede superar los 150 caracteres.");

        RuleFor(x => x.MetodoDepreciacion)
            .NotEmpty().WithMessage("El método de depreciación es obligatorio.")
            .Must(metodo => string.Equals(
                metodo,
                DepreciacionCalculadora.MetodoLineaRecta,
                StringComparison.OrdinalIgnoreCase))
            .WithMessage("El método de depreciación debe ser Línea recta.");
    }
}
