using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Catalogos;

namespace AssetManager.Application.Interfaces;

/// <summary>
/// Altas, ediciones y bajas de los catálogos de activos. Los nombres son
/// únicos dentro de cada catálogo.
/// </summary>
public interface ICatalogoService
{
    /// <summary>Elementos del catálogo ordenados por nombre.</summary>
    Task<IReadOnlyList<CatalogoItemDto>> ListarAsync(
        TipoCatalogo tipo,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea un elemento; <paramref name="cuentaDepartamento"/> solo se usa en el
    /// catálogo de departamentos.
    /// </summary>
    Task<ResultadoOperacion> CrearAsync(
        TipoCatalogo tipo,
        string nombre,
        string? cuentaDepartamento = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza un elemento; <paramref name="cuentaDepartamento"/> solo se usa en el
    /// catálogo de departamentos.
    /// </summary>
    Task<ResultadoOperacion> ActualizarAsync(
        TipoCatalogo tipo,
        int id,
        string nombre,
        string? cuentaDepartamento = null,
        CancellationToken cancellationToken = default);

    Task<ResultadoOperacion> EliminarAsync(
        TipoCatalogo tipo,
        int id,
        CancellationToken cancellationToken = default);
}
