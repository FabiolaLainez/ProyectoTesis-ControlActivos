using AssetManager.Application.Common;
using FluentValidation;

namespace AssetManager.Application.Validators;

/// <summary>Reglas reutilizables para direcciones de correo electrónico.</summary>
public static class ReglasCorreo
{
    /// <summary>
    /// Exige que el dominio del correo pertenezca a la lista blanca configurable
    /// (<c>Seguridad:DominiosCorreoPermitidos</c>). Si el correo no tiene '@',
    /// la regla se omite para que el mensaje lo produzca <c>EmailAddress()</c>.
    /// </summary>
    /// <typeparam name="T">Tipo del DTO que se valida.</typeparam>
    /// <param name="regla">Regla en curso sobre el correo.</param>
    /// <param name="opciones">Lista blanca de dominios.</param>
    /// <returns>La misma regla, para poder encadenar más validaciones.</returns>
    public static IRuleBuilderOptions<T, string> DominioPermitido<T>(
        this IRuleBuilder<T, string> regla,
        OpcionesDominiosCorreo opciones)
    {
        return regla
            .Must(correo => opciones.DominioPermitido(correo))
            .WithMessage(_ =>
                "El dominio del correo no está permitido. Dominios aceptados: " +
                string.Join(", ", opciones.ListaDominios) + ".");
    }
}
