using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Activos;

namespace AssetManager.Application.Interfaces;

/// <summary>Accesos al catálogo de activos (Fase 2).</summary>
public interface IActivoService
{
    Task<PagedResult<ActivoListadoDto>> BuscarAsync(
        ActivoFiltro filtro,
        CancellationToken cancellationToken = default);

    Task<ActivoFormDto?> ObtenerAsync(string codigo, CancellationToken cancellationToken = default);

    /// <summary>Listado completo para los selectores (código y descripción).</summary>
    Task<IReadOnlyList<ActivoFormDto>> ListarAsync(CancellationToken cancellationToken = default);

    /// <summary>Rutas relativas de las imágenes del activo, en orden.</summary>
    Task<IReadOnlyList<string>> ObtenerImagenesAsync(
        string codigo,
        CancellationToken cancellationToken = default);

    /// <summary>Siguiente código consecutivo y su código de inventario con 5 dígitos.</summary>
    Task<(string Codigo, string CodigoInventario)> ObtenerSiguienteCodigoAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Valores de los catálogos (estados, marcas, líneas y proveedores) desde la base de datos.</summary>
    Task<CatalogosActivosDto> ObtenerCatalogosAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Cuenta de departamento por nombre para mostrarla junto al nombre
    /// ("101-02 / Enfermería"); null si el departamento no tiene cuenta.
    /// </summary>
    Task<string?> ObtenerCuentaDepartamentoAsync(
        string nombreDepartamento,
        CancellationToken cancellationToken = default);

    Task<ResultadoOperacion> CrearAsync(
        ActivoFormDto dto,
        IReadOnlyList<string> rutasImagenes,
        string? rutaFacturaPdf,
        CancellationToken cancellationToken = default);

    Task<ResultadoOperacion> ActualizarAsync(
        ActivoFormDto dto,
        IReadOnlyList<string> rutasImagenesNuevas,
        IReadOnlyList<string> rutasImagenesQuitar,
        string? rutaFacturaPdf,
        CancellationToken cancellationToken = default);
}
