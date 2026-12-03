using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Notificacion;

namespace AssetManager.Web.Models;

public sealed class NotificacionesIndexViewModel
{
    public PagedResult<NotificacionListadoDto> Resultado { get; init; } =
        PagedResult<NotificacionListadoDto>.Vacio();

    public NotificacionFiltro Filtro { get; init; } = new();

    public NotificacionOpcionesFiltroDto Opciones { get; init; } = new();
}
