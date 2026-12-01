using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Usuarios;

namespace AssetManager.Application.Interfaces;

public interface IUsuarioService
{
    Task<PagedResult<UsuarioListadoDto>> BuscarAsync(UsuarioFiltro filtro, CancellationToken cancellationToken = default);

    Task<UsuarioDetalleDto?> ObtenerAsync(string id, CancellationToken cancellationToken = default);

    Task<ResultadoOperacion> CrearAsync(UsuarioCrearDto dto, CancellationToken cancellationToken = default);

    Task<ResultadoOperacion> ActualizarAsync(UsuarioEditarDto dto, CancellationToken cancellationToken = default);

    Task<ResultadoOperacion> CambiarActivoAsync(string id, bool activo, CancellationToken cancellationToken = default);

    Task<ResultadoOperacion> ResetPasswordAsync(ResetPasswordAdminDto dto, CancellationToken cancellationToken = default);

    Task<ResultadoOperacion> DesbloquearAsync(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> ObtenerNombresRolesAsync(CancellationToken cancellationToken = default);
}
