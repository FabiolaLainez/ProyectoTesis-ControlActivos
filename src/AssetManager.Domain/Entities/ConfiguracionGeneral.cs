using AssetManager.Domain.Common;

namespace AssetManager.Domain.Entities;

/// <summary>
/// Configuración general de la empresa. Es una tabla de un único registro (Id = 1).
/// </summary>
public sealed class ConfiguracionGeneral : IAuditable
{
    public const int IdUnico = 1;

    public int Id { get; set; } = IdUnico;

    public string NombreEmpresa { get; set; } = string.Empty;

    public string? Telefono { get; set; }

    public string? Direccion { get; set; }

    public string? EmailContacto { get; set; }

    /// <summary>Ruta absoluta en el servidor donde se almacenan las fotos de activos.</summary>
    public string ImagenesPath { get; set; } = string.Empty;

    /// <summary>Ruta o URL del logo de la empresa.</summary>
    public string? LogoPath { get; set; }

    /// <summary>
    /// Años de vida útil usados para calcular la fecha de fin de vida útil en
    /// las alertas de baja (FechaFactura + estos años).
    /// </summary>
    public int AniosVidaUtil { get; set; } = 5;

    /// <summary>
    /// Correos de los jefes de área que reciben las alertas y solicitudes de
    /// autorización de baja, separados por ';' o ','.
    /// </summary>
    public string? EmailsNotificacionBajas { get; set; }

    /// <summary>
    /// Correos del encargado AF (segunda etapa de la autorización de baja),
    /// separados por ';' o ','.
    /// </summary>
    public string? EmailsEncargadoAf { get; set; }

    public DateTime FechaModificacion { get; set; } = DateTime.UtcNow;

    public string? ModificadoPor { get; set; }
}
