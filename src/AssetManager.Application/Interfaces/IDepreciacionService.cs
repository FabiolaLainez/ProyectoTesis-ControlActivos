using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Depreciacion;

namespace AssetManager.Application.Interfaces;

/// <summary>Persistencia de los cálculos de depreciación (Fase 2).</summary>
public interface IDepreciacionService
{
    Task<ResultadoOperacion> CrearAsync(
        DepreciacionFormDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Actualiza un cálculo guardado; devuelve error si el id no existe.</summary>
    Task<ResultadoOperacion> ActualizarAsync(
        int id,
        DepreciacionFormDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Elimina un cálculo guardado; devuelve error si el id no existe.</summary>
    Task<ResultadoOperacion> EliminarAsync(
        int id,
        CancellationToken cancellationToken = default);

    /// <summary>Un cálculo guardado por su identificador, con los datos del activo.</summary>
    Task<DepreciacionListadoDto?> ObtenerPorIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    /// <summary>Historial de cálculos guardados de un activo, del más reciente al más antiguo.</summary>
    Task<PagedResult<DepreciacionListadoDto>> BuscarHistorialAsync(
        string codigoActivo,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Todos los cálculos guardados (reporte general), filtrados por el mismo
    /// término de búsqueda del listado de activos.
    /// </summary>
    Task<PagedResult<DepreciacionListadoDto>> ListarAsync(
        string? busqueda,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}
