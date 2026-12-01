using AssetManager.Application.Common;
using FluentValidation;

namespace AssetManager.Application.Validators;

public static class ReglasPassword
{
    public static IRuleBuilderOptions<T, string> PasswordSegura<T>(this IRuleBuilder<T, string> regla)
    {
        return regla
            .NotEmpty().WithMessage("La contraseña es obligatoria.")
            .MinimumLength(PoliticaPassword.LongitudMinima).WithMessage(PoliticaPassword.MensajeLongitud)
            .Matches("[A-Z]").WithMessage(PoliticaPassword.MensajeMayuscula)
            .Matches("[a-z]").WithMessage(PoliticaPassword.MensajeMinuscula)
            .Matches("[0-9]").WithMessage(PoliticaPassword.MensajeDigito)
            .Matches("[^a-zA-Z0-9]").WithMessage(PoliticaPassword.MensajeCaracterEspecial);
    }
}
