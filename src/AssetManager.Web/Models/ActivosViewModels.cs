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

    public PagedResult<DepreciacionListadoDto> Historial { get; init; } =
        PagedResult<DepreciacionListadoDto>.Vacio();
}

public sealed class ManualActivoViewModel
{
    public string Titulo { get; init; } = string.Empty;

    public string Descripcion { get; init; } = string.Empty;

    public string Url { get; init; } = string.Empty;
}
