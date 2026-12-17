using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Usuarios;
using FluentValidation;
using Microsoft.Extensions.Options;

namespace AssetManager.Application.Validators;

public sealed class UsuarioCrearValidator : AbstractValidator<UsuarioCrearDto>
{
    public UsuarioCrearValidator(IOptions<OpcionesDominiosCorreo> dominiosCorreo)
    {
        RuleFor(x => x.NombreCompleto)
            .NotEmpty().WithMessage("El nombre completo es obligatorio.")
            .MaximumLength(150).WithMessage("El nombre completo no puede superar los 150 caracteres.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("El correo electrónico es obligatorio.")
            .EmailAddress().WithMessage("El correo electrónico no es válido.")
            .DominioPermitido(dominiosCorreo.Value)
            .MaximumLength(256).WithMessage("El correo electrónico no puede superar los 256 caracteres.");

        RuleFor(x => x.Rol)
            .NotEmpty().WithMessage("Debe seleccionar un rol.");
    }
}

public sealed class UsuarioEditarValidator : AbstractValidator<UsuarioEditarDto>
{
    public UsuarioEditarValidator(IOptions<OpcionesDominiosCorreo> dominiosCorreo)
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("El usuario es obligatorio.");

        RuleFor(x => x.NombreCompleto)
            .NotEmpty().WithMessage("El nombre completo es obligatorio.")
            .MaximumLength(150).WithMessage("El nombre completo no puede superar los 150 caracteres.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("El correo electrónico es obligatorio.")
            .EmailAddress().WithMessage("El correo electrónico no es válido.")
            .DominioPermitido(dominiosCorreo.Value)
            .MaximumLength(256).WithMessage("El correo electrónico no puede superar los 256 caracteres.");

        RuleFor(x => x.Rol)
            .NotEmpty().WithMessage("Debe seleccionar un rol.");
    }
}

public sealed class ResetPasswordAdminValidator : AbstractValidator<ResetPasswordAdminDto>
{
    public ResetPasswordAdminValidator()
    {
        RuleFor(x => x.UsuarioId)
            .NotEmpty().WithMessage("El usuario es obligatorio.");

        RuleFor(x => x.Password)
            .PasswordSegura();

        RuleFor(x => x.ConfirmarPassword)
            .NotEmpty().WithMessage("Debe confirmar la contraseña.")
            .Equal(x => x.Password).WithMessage("La confirmación no coincide con la contraseña.");
    }
}
