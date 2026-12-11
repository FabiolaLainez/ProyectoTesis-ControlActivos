using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Configuracion;
using AssetManager.Application.Dtos.Notificacion;

namespace AssetManager.Application.Interfaces;

public interface IConfiguracionService
{
    Task<ConfiguracionGeneralDto> ObtenerAsync(CancellationToken cancellationToken = default);

    Task<ResultadoOperacion> GuardarAsync(ConfiguracionGeneralDto dto, CancellationToken cancellationToken = default);

    /// <summary>Ajustes del módulo de notificaciones (vida útil y destinatarios).</summary>
    Task<NotificacionConfiguracionDto> ObtenerNotificacionesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda solo los ajustes de notificaciones; el resto de la configuración
    /// general se conserva sin cambios.
    /// </summary>
    Task<ResultadoOperacion> GuardarNotificacionesAsync(
        NotificacionConfiguracionDto dto,
        CancellationToken cancellationToken = default);

    void InvalidarCache();
}
