using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Configuracion;
using AssetManager.Application.Interfaces;
using FluentValidation;

namespace AssetManager.Application.Validators;

public sealed class ConfiguracionValidator : AbstractValidator<ConfiguracionGeneralDto>
{
    public ConfiguracionValidator(IDirectorioService directorioService)
    {
        ClassLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.NombreEmpresa)
            .NotEmpty().WithMessage("El nombre de la empresa es obligatorio.")
            .MaximumLength(200).WithMessage("El nombre no puede superar los 200 caracteres.");

        RuleFor(x => x.ImagenesPath)
            .NotEmpty().WithMessage("La ruta de imágenes es obligatoria.")
            .MaximumLength(500).WithMessage("La ruta no puede superar los 500 caracteres.")
            .Must(directorioService.ExisteOCreable)
            .WithMessage("La ruta de imágenes no existe y no se pudo crear. Verifique la ruta y los permisos del servidor.");

        RuleFor(x => x.EmailContacto)
            .EmailAddress().WithMessage("El correo de contacto no es válido.")
            .MaximumLength(256)
            .When(x => !string.IsNullOrWhiteSpace(x.EmailContacto));

        RuleFor(x => x.Telefono).MaximumLength(50);
        RuleFor(x => x.Direccion).MaximumLength(300);
        RuleFor(x => x.LogoPath).MaximumLength(500);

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
