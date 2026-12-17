using System.ComponentModel.DataAnnotations;
using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Activos;
using AssetManager.Application.Dtos.Depreciacion;
using Microsoft.AspNetCore.Http;

namespace AssetManager.Web.Models;

public sealed class ActivosIndexViewModel
{
    public PagedResult<ActivoListadoDto> Resultado { get; init; } =
        PagedResult<ActivoListadoDto>.Vacio();

    public ActivoFiltro Filtro { get; init; } = new();
}

public sealed class ActivoFormViewModel
{
    public ActivoFormDto Activo { get; set; } = new();

    [Display(Name = "Imágenes")]
    public List<IFormFile> Imagenes { get; set; } = [];

    public IReadOnlyList<string> CentrosCostos { get; set; } = [];

    public IReadOnlyList<string> Marcas { get; set; } = [];

    public IReadOnlyList<string> Estados { get; set; } = [];

    public IReadOnlyList<string> Lineas { get; set; } = [];

    public IReadOnlyList<string> Tipos { get; set; } = [];

    public IReadOnlyList<string> Responsables { get; set; } = [];

    public IReadOnlyList<string> Proveedores { get; set; } = [];

    /// <summary>
    /// Cuenta de departamento por nombre; se muestra junto al nombre en el
    /// selector y en la hoja de impresión.
    /// </summary>
    public IReadOnlyDictionary<string, string?> CuentasDepartamentos { get; set; } =
        new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

    /// <summary>Rutas relativas de las imágenes ya guardadas del activo (solo edición).</summary>
    public IReadOnlyList<string> ImagenesExistentes { get; set; } = [];

    /// <summary>
    /// Rutas de las imágenes marcadas con «Quitar» en el formulario; solo se
    /// eliminan las que realmente pertenezcan al activo.
    /// </summary>
    public List<string> ImagenesQuitar { get; set; } = [];

    /// <summary>PDF de la factura que se sube en esta petición (un solo archivo).</summary>
    [Display(Name = "Factura (PDF)")]
    public IFormFile? FacturaPdf { get; set; }

    /// <summary>Marca para eliminar el PDF de la factura ya guardado.</summary>
    [Display(Name = "Quitar la factura actual")]
    public bool FacturaPdfQuitar { get; set; }

    public bool EsEdicion { get; set; }
}

/// <summary>Vista detalle del activo: resumen de sus datos y su historial de depreciación.</summary>
public sealed class ActivoDetalleViewModel
{
    public ActivoFormDto Activo { get; init; } = new();

    /// <summary>Rutas relativas de las imágenes del activo, en orden.</summary>
    public IReadOnlyList<string> Imagenes { get; init; } = [];

    public PagedResult<DepreciacionListadoDto> Historial { get; init; } =
        PagedResult<DepreciacionListadoDto>.Vacio();

    /// <summary>Cuenta de departamento del activo; null si no tiene cuenta.</summary>
    public string? CuentaDepartamento { get; init; }
}

/// <summary>Reporte imprimible de la ficha técnica de un activo.</summary>
public sealed class ActivoReporteViewModel
{
    public ActivoFormDto Activo { get; init; } = new();

    /// <summary>Rutas relativas de las imágenes del activo, en orden.</summary>
    public IReadOnlyList<string> Imagenes { get; init; } = [];

    /// <summary>Cuenta de departamento del activo; null si no tiene cuenta.</summary>
    public string? CuentaDepartamento { get; init; }
}
