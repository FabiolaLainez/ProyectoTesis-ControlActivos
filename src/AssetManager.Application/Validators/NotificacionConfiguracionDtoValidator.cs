using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Notificacion;
using FluentValidation;

namespace AssetManager.Application.Validators;

/// <summary>Reglas de la configuración del módulo de notificaciones.</summary>
public sealed class NotificacionConfiguracionDtoValidator : AbstractValidator<NotificacionConfiguracionDto>
{
    public NotificacionConfiguracionDtoValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.AniosVidaUtil)
            .InclusiveBetween(1, 100)
            .WithMessage("Los años de vida útil deben estar entre 1 y 100.");

        RuleFor(x => x.EmailsNotificacionBajas)
            .MaximumLength(500)
            .WithMessage("La lista de correos no puede superar los 500 caracteres.")
            .Must(ListaCorreos.TodosValidos)
            .WithMessage("La lista de correos de jefes de área contiene direcciones no válidas.")
            .When(x => !string.IsNullOrWhiteSpace(x.EmailsNotificacionBajas));

        RuleFor(x => x.EmailsEncargadoAf)
            .MaximumLength(500)
            .WithMessage("La lista de correos no puede superar los 500 caracteres.")
            .Must(ListaCorreos.TodosValidos)
            .WithMessage("La lista de correos del encargado AF contiene direcciones no válidas.")
            .When(x => !string.IsNullOrWhiteSpace(x.EmailsEncargadoAf));
    }
}
