using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Notificacion;
using AssetManager.Domain.Entities;

namespace AssetManager.Application.Interfaces;

/// <summary>
/// Gestiona las alertas de fin de vida útil de los activos: genera las
/// notificaciones, envía los correos y consulta el historial.
/// </summary>
public interface INotificacionService
{
    /// <summary>
    /// Revisa los activos y genera (y envía) las alertas que entraron en la
    /// ventana de anticipación. Devuelve la cantidad de notificaciones nuevas.
    /// </summary>
    Task<int> GenerarAlertasVidaUtilAsync(CancellationToken cancellationToken = default);

    Task<PagedResult<NotificacionListadoDto>> BuscarAsync(
        NotificacionFiltro filtro,
        CancellationToken cancellationToken = default);

    Task<NotificacionDetalleDto?> ObtenerAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<NotificacionOpcionesFiltroDto> ObtenerOpcionesAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Reintenta el envío del correo de una notificación existente.</summary>
    Task<ResultadoOperacion> ReenviarAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Registra la constancia de baja de un activo (tipo <c>Baja</c>, sin correo)
    /// cuando se da de baja desde el catálogo. Idempotente: solo crea una
    /// constancia por código.
    /// </summary>
    Task RegistrarConstanciaBajaAsync(Activo activo, CancellationToken cancellationToken = default);

    /// <summary>
    /// Resumen de alertas activas (activos notificados que aún no se han dado
    /// de baja) para el indicador de la barra superior.
    /// </summary>
    Task<ResumenAlertasDto> ObtenerResumenAlertasAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Aprueba la etapa actual de la autorización de baja en cascada
    /// (jefe de área → encargado AF) y envía el correo de la etapa siguiente
    /// o la confirmación final.
    /// </summary>
    Task<ResultadoOperacion> AutorizarAsync(
        int id,
        string aprobador,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default);

    /// <summary>Rechaza la solicitud de baja en la etapa actual, con motivo.</summary>
    Task<ResultadoOperacion> RechazarAsync(
        int id,
        string aprobador,
        IReadOnlyCollection<string> roles,
        string motivo,
        CancellationToken cancellationToken = default);
}
