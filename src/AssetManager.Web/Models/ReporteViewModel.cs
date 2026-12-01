using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Activos;
using AssetManager.Application.Dtos.Depreciacion;

namespace AssetManager.Web.Models;

/// <summary>Reporte imprimible del historial de depreciaciones.</summary>
public sealed class ReporteViewModel
{
    /// <summary>Equipo del reporte; null cuando es el listado general.</summary>
    public ActivoFormDto? Activo { get; set; }

    public string Titulo { get; set; } = "Historial de depreciaciones";

    /// <summary>
    /// true cuando la hoja es el historial completo del equipo: en lugar de
    /// detallar cada cálculo, muestra una sola sección con la información
    /// general de la depreciación.
    /// </summary>
    public bool Resumen { get; set; }

    /// <summary>Todos los cálculos que entran en el reporte (sin paginar).</summary>
    public PagedResult<DepreciacionListadoDto> Historial { get; set; } =
        PagedResult<DepreciacionListadoDto>.Vacio();
}
