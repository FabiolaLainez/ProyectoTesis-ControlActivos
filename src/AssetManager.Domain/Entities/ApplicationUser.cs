using AssetManager.Domain.Common;
using Microsoft.AspNetCore.Identity;

namespace AssetManager.Domain.Entities;

public sealed class ApplicationUser : IdentityUser, IAuditable
{
    public string NombreCompleto { get; set; } = string.Empty;

    public bool Activo { get; set; } = true;

    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

    public DateTime? UltimoAcceso { get; set; }

    /// <summary>Obliga al usuario a definir una nueva contraseña en el siguiente inicio de sesión.</summary>
    public bool DebeCambiarPassword { get; set; }

    /// <summary>Indica que la cuenta se desactivó automáticamente por inactividad y puede reactivarse por correo.</summary>
    public bool DesactivadoPorInactividad { get; set; }

    /// <summary>Hash del código de 6 dígitos enviado para reactivar la cuenta.</summary>
    public string? CodigoReactivacionHash { get; set; }

    /// <summary>Fecha y hora (UTC) en que expira el código de reactivación.</summary>
    public DateTime? CodigoReactivacionExpira { get; set; }

    /// <summary>Intentos fallidos de validación del código de reactivación.</summary>
    public int CodigoReactivacionIntentos { get; set; }
}
