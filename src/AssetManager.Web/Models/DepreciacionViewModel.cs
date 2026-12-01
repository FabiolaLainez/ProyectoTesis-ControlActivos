using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Activos;
using AssetManager.Application.Dtos.Depreciacion;

namespace AssetManager.Web.Models;

public sealed class DepreciacionViewModel
{
    /// <summary>Datos a llenar del cálculo (alta o edición).</summary>
    public DepreciacionFormDto Depreciacion { get; set; } = new();

    /// <summary>Equipos del catálogo: listado principal de la pantalla.</summary>
    public PagedResult<ActivoListadoDto> Equipos { get; set; } =
        PagedResult<ActivoListadoDto>.Vacio();

    /// <summary>Equipos disponibles para elegir en el formulario de creación.</summary>
    public IReadOnlyList<ActivoFormDto> Activos { get; set; } = [];

    /// <summary>Cálculos guardados de un equipo (vista Historial).</summary>
    public PagedResult<DepreciacionListadoDto> Historial { get; set; } =
        PagedResult<DepreciacionListadoDto>.Vacio();

    /// <summary>Id del cálculo que se está editando; null cuando se crea uno nuevo.</summary>
    public int? IdEdicion { get; set; }

    /// <summary>
    /// El formulario de alta/edición está visible. Por defecto la pantalla solo
    /// muestra el listado de equipos, como el módulo de activos.
    /// </summary>
    public bool MostrarFormulario { get; set; }

    /// <summary>Filtros del listado de equipos.</summary>
    public ActivoFiltro Filtro { get; set; } = new();
}
