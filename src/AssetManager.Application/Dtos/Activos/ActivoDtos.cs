using System.ComponentModel.DataAnnotations;
using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Depreciacion;
using AssetManager.Application.Validators;

namespace AssetManager.Application.Dtos.Activos;

/// <summary>Filtros del listado de activos.</summary>
public sealed class ActivoFiltro
{
    public string? Busqueda { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    /// <summary>
    /// Solo los activos que ya tienen al menos un cálculo de depreciación
    /// guardado. Lo usa el botón «Depreciados» de la pantalla de depreciación.
    /// </summary>
    public bool SoloDepreciados { get; set; }
}

/// <summary>Fila del listado de activos.</summary>
public sealed class ActivoListadoDto
{
    public string Codigo { get; set; } = string.Empty;

    public string CodigoInventario { get; set; } = string.Empty;

    public string DescripcionEquipo { get; set; } = string.Empty;

    public string CentroCostosDepartamento { get; set; } = string.Empty;

    public string Marca { get; set; } = string.Empty;

    public string Estado { get; set; } = string.Empty;

    public string Linea { get; set; } = string.Empty;

    public string Tipo { get; set; } = string.Empty;

    public string Responsable { get; set; } = string.Empty;
}

/// <summary>Datos del formulario de activo; se validan con FluentValidation y DataAnnotations y se persisten en la base de datos.</summary>
public sealed class ActivoFormDto
{
    [Required(ErrorMessage = "El código es obligatorio.")]
    [StringLength(50, ErrorMessage = "El código no puede superar los 50 caracteres.")]
    [Display(Name = "Código")]
    public string Codigo { get; set; } = string.Empty;

    [Required(ErrorMessage = "El código de inventario es obligatorio.")]
    [StringLength(20, ErrorMessage = "El código de inventario no puede superar los 20 caracteres.")]
    [RegularExpression(
        "^[A-Za-z0-9-]+$",
        ErrorMessage = "El código de inventario solo puede contener letras, números y guiones.")]
    [Display(Name = "Código de inventario")]
    public string CodigoInventario { get; set; } = string.Empty;

    [Required(ErrorMessage = "La descripción del equipo es obligatoria.")]
    [StringLength(200, ErrorMessage = "La descripción no puede superar los 200 caracteres.")]
    [Display(Name = "Descripción del equipo")]
    public string DescripcionEquipo { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "La unidad no puede superar los 50 caracteres.")]
    [Display(Name = "Unidad")]
    public string? Unidad { get; set; }

    [Required(ErrorMessage = "El departamento es obligatorio.")]
    [StringLength(150, ErrorMessage = "El departamento no puede superar los 150 caracteres.")]
    [Display(Name = "Cuenta / Departamento")]
    public string CentroCostosDepartamento { get; set; } = string.Empty;

    [Required(ErrorMessage = "La ubicación es obligatoria.")]
    [StringLength(150, ErrorMessage = "La ubicación no puede superar los 150 caracteres.")]
    [Display(Name = "Ubicación")]
    public string Ubicacion { get; set; } = string.Empty;

    [StringLength(100, ErrorMessage = "El modelo no puede superar los 100 caracteres.")]
    [Display(Name = "Modelo")]
    public string? Modelo { get; set; }

    [StringLength(100, ErrorMessage = "La serie no puede superar los 100 caracteres.")]
    [Display(Name = "Serie")]
    public string? Serie { get; set; }

    [Required(ErrorMessage = "La marca es obligatoria.")]
    [StringLength(100, ErrorMessage = "La marca no puede superar los 100 caracteres.")]
    [Display(Name = "Marca")]
    public string Marca { get; set; } = string.Empty;

    [Required(ErrorMessage = "El estado es obligatorio.")]
    [StringLength(100, ErrorMessage = "El estado no puede superar los 100 caracteres.")]
    [Display(Name = "Estado")]
    public string Estado { get; set; } = string.Empty;

    [Required(ErrorMessage = "La línea es obligatoria.")]
    [StringLength(100, ErrorMessage = "La línea no puede superar los 100 caracteres.")]
    [Display(Name = "Línea")]
    public string Linea { get; set; } = string.Empty;

    [Required(ErrorMessage = "El tipo es obligatorio.")]
    [StringLength(100, ErrorMessage = "El tipo no puede superar los 100 caracteres.")]
    [Display(Name = "Tipo")]
    public string Tipo { get; set; } = string.Empty;

    [Required(ErrorMessage = "El responsable es obligatorio.")]
    [StringLength(150, ErrorMessage = "El responsable no puede superar los 150 caracteres.")]
    [Display(Name = "Responsable")]
    public string Responsable { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "El número de factura no puede superar los 50 caracteres.")]
    [Display(Name = "Número de factura")]
    public string? NumeroFactura { get; set; }

    [DataType(DataType.Date)]
    [FechaNoFutura(ErrorMessage = "La fecha de factura no puede ser posterior a hoy.")]
    [Display(Name = "Fecha de factura")]
    public DateTime? FechaFactura { get; set; }

    [StringLength(150, ErrorMessage = "El nombre del proveedor no puede superar los 150 caracteres.")]
    [Display(Name = "Nombre del proveedor")]
    public string? NombreProveedor { get; set; }

    /// <summary>
    /// Ruta relativa del PDF de la factura ya guardado. No se enlaza desde el
    /// formulario: el controlador la toma siempre de la base de datos para que
    /// una petición manipulada no pueda apuntar a otra ruta.
    /// </summary>
    [StringLength(500, ErrorMessage = "La ruta de la factura no puede superar los 500 caracteres.")]
    public string? FacturaPdfPath { get; set; }
}

/// <summary>Valores de los catálogos que alimentan los selectores del formulario de activos.</summary>
public sealed class CatalogosActivosDto
{
    public IReadOnlyList<string> Estados { get; init; } = [];

    public IReadOnlyList<string> Marcas { get; init; } = [];

    public IReadOnlyList<string> Lineas { get; init; } = [];

    public IReadOnlyList<string> Proveedores { get; init; } = [];

    public IReadOnlyList<string> Departamentos { get; init; } = [];

    /// <summary>
    /// Cuenta de departamento por nombre (p. ej. "Enfermería" → "101-02");
    /// se muestra junto al nombre en formulario, detalle e impresión.
    /// </summary>
    public IReadOnlyDictionary<string, string?> CuentasDepartamentos { get; init; } =
        new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
}

/// <summary>Resultado del detalle de un activo: resumen, imágenes e historial de depreciación.</summary>
public sealed class DetalleActivoDto
{
    public ActivoFormDto Activo { get; init; } = new();

    /// <summary>Rutas relativas de las imágenes del activo, en orden.</summary>
    public IReadOnlyList<string> Imagenes { get; init; } = [];

    public PagedResult<DepreciacionListadoDto> Historial { get; init; } =
        PagedResult<DepreciacionListadoDto>.Vacio();
}
