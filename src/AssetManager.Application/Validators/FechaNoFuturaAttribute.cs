using System.ComponentModel.DataAnnotations;

namespace AssetManager.Application.Validators;

/// <summary>
/// Valida que una fecha no sea posterior a hoy. Al ser DataAnnotations, el mensaje
/// también se muestra en la interfaz (ModelState lleva la clave completa del campo).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
public sealed class FechaNoFuturaAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        if (value is null)
        {
            // Campo opcional: no hay fecha que validar.
            return true;
        }

        return value is DateTime fecha && fecha.Date <= DateTime.Today;
    }
}
