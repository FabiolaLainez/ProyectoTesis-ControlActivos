using AssetManager.Application.Dtos.Activos;
using FluentValidation;

namespace AssetManager.Application.Validators;

/// <summary>Reglas del formulario de activos.</summary>
public sealed class ActivoValidator : AbstractValidator<ActivoFormDto>
{
    public ActivoValidator()
    {
        RuleFor(x => x.Codigo)
            .NotEmpty().WithMessage("El código es obligatorio.")
            .MaximumLength(50).WithMessage("El código no puede superar los 50 caracteres.");

        RuleFor(x => x.CodigoInventario)
            .NotEmpty().WithMessage("El código de inventario es obligatorio.")
            .MaximumLength(20).WithMessage("El código de inventario no puede superar los 20 caracteres.")
            .Matches("^[A-Za-z0-9-]+$")
            .WithMessage("El código de inventario solo puede contener letras, números y guiones.")
            .Must((activo, codigoInventario) =>
                !int.TryParse(activo.Codigo, out var numero)
                || string.Equals(codigoInventario, numero.ToString("D5"), StringComparison.Ordinal))
            .WithMessage("El código de inventario debe corresponder al código con 5 dígitos (por ejemplo, 371 → 00371).");

        RuleFor(x => x.DescripcionEquipo)
            .NotEmpty().WithMessage("La descripción del equipo es obligatoria.")
            .MaximumLength(200).WithMessage("La descripción no puede superar los 200 caracteres.");

        RuleFor(x => x.Unidad)
            .MaximumLength(50).WithMessage("La unidad no puede superar los 50 caracteres.");

        RuleFor(x => x.CentroCostosDepartamento)
            .NotEmpty().WithMessage("El centro de costos o departamento es obligatorio.")
            .MaximumLength(150)
            .WithMessage("El centro de costos o departamento no puede superar los 150 caracteres.");

        RuleFor(x => x.Ubicacion)
            .NotEmpty().WithMessage("La ubicación es obligatoria.")
            .MaximumLength(150).WithMessage("La ubicación no puede superar los 150 caracteres.");

        RuleFor(x => x.Modelo)
            .MaximumLength(100).WithMessage("El modelo no puede superar los 100 caracteres.");

        RuleFor(x => x.Serie)
            .MaximumLength(100).WithMessage("La serie no puede superar los 100 caracteres.");

        RuleFor(x => x.Marca)
            .NotEmpty().WithMessage("La marca es obligatoria.")
            .MaximumLength(100).WithMessage("La marca no puede superar los 100 caracteres.");

        RuleFor(x => x.Estado)
            .NotEmpty().WithMessage("El estado es obligatorio.")
            .MaximumLength(100).WithMessage("El estado no puede superar los 100 caracteres.");

        RuleFor(x => x.Linea)
            .NotEmpty().WithMessage("La línea es obligatoria.")
            .MaximumLength(100).WithMessage("La línea no puede superar los 100 caracteres.");

        RuleFor(x => x.Tipo)
            .NotEmpty().WithMessage("El tipo es obligatorio.")
            .MaximumLength(100).WithMessage("El tipo no puede superar los 100 caracteres.");

        RuleFor(x => x.Responsable)
            .NotEmpty().WithMessage("El responsable es obligatorio.")
            .MaximumLength(150).WithMessage("El responsable no puede superar los 150 caracteres.");

        RuleFor(x => x.NumeroFactura)
            .MaximumLength(50).WithMessage("El número de factura no puede superar los 50 caracteres.");

        RuleFor(x => x.FechaFactura)
            .Must(fecha => !fecha.HasValue || fecha.Value.Date <= DateTime.Today)
            .WithMessage("La fecha de factura no puede ser posterior a hoy.");

        RuleFor(x => x.NombreProveedor)
            .MaximumLength(150).WithMessage("El nombre del proveedor no puede superar los 150 caracteres.");
    }
}
