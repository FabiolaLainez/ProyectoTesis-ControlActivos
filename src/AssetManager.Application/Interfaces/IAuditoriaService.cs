using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Auditoria;

namespace AssetManager.Application.Interfaces;

public interface IAuditoriaService
{
    Task RegistrarAsync(RegistroAuditoria registro, CancellationToken cancellationToken = default);

    Task<PagedResult<AuditoriaListadoDto>> BuscarAsync(AuditoriaFiltro filtro, CancellationToken cancellationToken = default);

    Task<AuditoriaOpcionesFiltroDto> ObtenerOpcionesAsync(CancellationToken cancellationToken = default);
}
