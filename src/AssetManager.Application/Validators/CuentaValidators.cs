using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Cuenta;
using FluentValidation;
using Microsoft.Extensions.Options;

namespace AssetManager.Application.Validators;

public sealed class LoginValidator : AbstractValidator<LoginDto>
{
    public LoginValidator(IOptions<OpcionesDominiosCorreo> dominiosCorreo)
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("El correo electrónico es obligatorio.")
            .EmailAddress().WithMessage("El correo electrónico no es válido.")
            .DominioPermitido(dominiosCorreo.Value);

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("La contraseña es obligatoria.");
    }
}

public sealed class CambiarPasswordValidator : AbstractValidator<CambiarPasswordDto>
{
    public CambiarPasswordValidator()
    {
        RuleFor(x => x.PasswordActual)
            .NotEmpty().WithMessage("Debe indicar la contraseña actual.");

        RuleFor(x => x.PasswordNueva)
            .Cascade(CascadeMode.Stop)
            .PasswordSegura()
            .NotEqual(x => x.PasswordActual).WithMessage("La nueva contraseña debe ser diferente a la actual.");

        RuleFor(x => x.ConfirmarPassword)
            .NotEmpty().WithMessage("Debe confirmar la nueva contraseña.")
            .Equal(x => x.PasswordNueva).WithMessage("La confirmación no coincide con la nueva contraseña.");
    }
}

public sealed class RecuperarPasswordValidator : AbstractValidator<RecuperarPasswordDto>
{
    public RecuperarPasswordValidator(IOptions<OpcionesDominiosCorreo> dominiosCorreo)
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("El correo electrónico es obligatorio.")
            .EmailAddress().WithMessage("El correo electrónico no es válido.")
            .DominioPermitido(dominiosCorreo.Value);
    }
}

public sealed class ResetPasswordValidator : AbstractValidator<ResetPasswordDto>
{
    public ResetPasswordValidator(IOptions<OpcionesDominiosCorreo> dominiosCorreo)
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("El correo electrónico es obligatorio.")
            .EmailAddress().WithMessage("El correo electrónico no es válido.")
            .DominioPermitido(dominiosCorreo.Value);

        RuleFor(x => x.Token)
            .NotEmpty().WithMessage("El enlace de recuperación no es válido.");

        RuleFor(x => x.Password)
            .PasswordSegura();

        RuleFor(x => x.ConfirmarPassword)
            .NotEmpty().WithMessage("Debe confirmar la contraseña.")
            .Equal(x => x.Password).WithMessage("La confirmación no coincide con la contraseña.");
    }
}

public sealed class SolicitarReactivacionValidator : AbstractValidator<SolicitarReactivacionDto>
{
    public SolicitarReactivacionValidator(IOptions<OpcionesDominiosCorreo> dominiosCorreo)
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("El correo electrónico es obligatorio.")
            .EmailAddress().WithMessage("El correo electrónico no es válido.")
            .DominioPermitido(dominiosCorreo.Value);
    }
}

public sealed class ReactivarCuentaValidator : AbstractValidator<ReactivarCuentaDto>
{
    public ReactivarCuentaValidator(IOptions<OpcionesDominiosCorreo> dominiosCorreo)
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("El correo electrónico es obligatorio.")
            .EmailAddress().WithMessage("El correo electrónico no es válido.")
            .DominioPermitido(dominiosCorreo.Value);

        RuleFor(x => x.Codigo)
            .NotEmpty().WithMessage("El código de reactivación es obligatorio.")
            .Matches("^[0-9]{6}$").WithMessage("El código debe tener 6 dígitos.");
    }
}

public sealed class PrimerAccesoValidator : AbstractValidator<PrimerAccesoDto>
{
    public PrimerAccesoValidator(IOptions<OpcionesDominiosCorreo> dominiosCorreo)
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("El correo electrónico es obligatorio.")
            .EmailAddress().WithMessage("El correo electrónico no es válido.")
            .DominioPermitido(dominiosCorreo.Value);

        RuleFor(x => x.Password)
            .PasswordSegura();

        RuleFor(x => x.ConfirmarPassword)
            .NotEmpty().WithMessage("Debe confirmar la contraseña.")
            .Equal(x => x.Password).WithMessage("La confirmación no coincide con la contraseña.");
    }
}
