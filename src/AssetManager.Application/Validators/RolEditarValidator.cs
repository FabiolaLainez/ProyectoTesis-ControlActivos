using AssetManager.Application.Dtos.Roles;
using FluentValidation;

namespace AssetManager.Application.Validators;

public sealed class RolEditarValidator : AbstractValidator<RolEditarDto>
{
    public RolEditarValidator()
    {
        RuleFor(x => x.Nombre)
            .NotEmpty().WithMessage("El nombre del rol es obligatorio.")
            .MaximumLength(100).WithMessage("El nombre del rol no puede superar los 100 caracteres.");

        RuleFor(x => x.Descripcion)
            .MaximumLength(250).WithMessage("La descripción no puede superar los 250 caracteres.");
    }
}
