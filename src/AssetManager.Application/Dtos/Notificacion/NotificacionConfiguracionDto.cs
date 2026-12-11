using System.ComponentModel.DataAnnotations;

namespace AssetManager.Application.Dtos.Notificacion;

/// <summary>
/// Ajustes del módulo de notificaciones: vida útil de los activos y
/// destinatarios de la autorización de baja en cascada.
/// </summary>
public sealed class NotificacionConfiguracionDto
{
    [Range(1, 100, ErrorMessage = "Los años de vida útil deben estar entre 1 y 100.")]
    [Display(Name = "Años de vida útil para alertas de baja")]
    public int AniosVidaUtil { get; set; } = 5;

    [StringLength(500, ErrorMessage = "La lista de correos no puede superar los 500 caracteres.")]
    [Display(Name = "Correos de jefes de área (etapa 1 de autorización)")]
    public string? EmailsNotificacionBajas { get; set; }

    [StringLength(500, ErrorMessage = "La lista de correos no puede superar los 500 caracteres.")]
    [Display(Name = "Correos del encargado AF (etapa 2 de autorización)")]
    public string? EmailsEncargadoAf { get; set; }
}
