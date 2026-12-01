using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Roles;

namespace AssetManager.Application.Interfaces;

public interface IRolService
{
    Task<PagedResult<RolListadoDto>> ListarAsync(RolFiltro filtro, CancellationToken cancellationToken = default);

    Task<RolDetalleDto?> ObtenerAsync(string id, CancellationToken cancellationToken = default);

    Task<RolEditarDto?> ObtenerParaEditarAsync(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PermisoGrupoDto>> ObtenerMatrizPermisosAsync(CancellationToken cancellationToken = default);

    Task<ResultadoOperacion> CrearAsync(RolEditarDto dto, CancellationToken cancellationToken = default);

    Task<ResultadoOperacion> ActualizarAsync(RolEditarDto dto, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> ObtenerNombresAsync(CancellationToken cancellationToken = default);
}
