using System.ComponentModel.DataAnnotations;
using AssetManager.Application.Calculos;

namespace AssetManager.Application.Dtos.Depreciacion;

/// <summary>
/// Datos del formulario de depreciación. La descripción se toma del activo
/// seleccionado y cada cálculo válido se persiste en la base de datos.
/// </summary>
public sealed class DepreciacionFormDto
{
    [Required(ErrorMessage = "Seleccione un activo.")]
    [Display(Name = "Activo")]
    public string CodigoActivo { get; set; } = string.Empty;

    [Display(Name = "Descripción del activo")]
    public string? DescripcionActivo { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Fecha de adquisición")]
    public DateTime? FechaAdquisicion { get; set; }

    // Sin [Range]: la validación del navegador compararía «10,000» contra un
    // número y lo rechazaría. El mismo rango lo exige DepreciacionValidator
    // en el servidor, con el mismo mensaje.
    [Required(ErrorMessage = "El valor de adquisición es obligatorio.")]
    [Display(Name = "Valor de adquisición")]
    [DisplayFormat(DataFormatString = "{0:#,##0.##}", ApplyFormatInEditMode = true)]
    public decimal? ValorAdquisicion { get; set; }

    // Opcional y sin [Range] por la misma razón que el valor de adquisición;
    // DepreciacionValidator exige que no sea negativo ni supere el costo.
    [Display(Name = "Valor residual")]
    [DisplayFormat(DataFormatString = "{0:#,##0.##}", ApplyFormatInEditMode = true)]
    public decimal? ValorResidual { get; set; }

    [Required(ErrorMessage = "La fecha de inicio de depreciación es obligatoria.")]
    [DataType(DataType.Date)]
    [Display(Name = "Fecha de inicio de depreciación")]
    public DateTime? FechaInicioDepreciacion { get; set; }

    [Required(ErrorMessage = "La fecha final de depreciación es obligatoria.")]
    [DataType(DataType.Date)]
    [Display(Name = "Fecha final de depreciación")]
    public DateTime? FechaFinalDepreciacion { get; set; }

    [Range(typeof(decimal), "0.01", "100", ErrorMessage = "La tasa de depreciación debe estar entre 0.01% y 100%.")]
    [Display(Name = "Tasa de depreciación")]
    public decimal TasaDepreciacion { get; set; } = DepreciacionCalculadora.TasaPredeterminada;

    [Range(0, 100, ErrorMessage = "El porcentaje de residual debe estar entre 0% y 100%.")]
    [Display(Name = "% de residual")]
    public decimal PorcentajeResidual { get; set; } = 10m;

    [Required(ErrorMessage = "Los años de vida útil son obligatorios.")]
    [Range(1, 100, ErrorMessage = "Los años de vida útil deben estar entre 1 y 100.")]
    [Display(Name = "Años de vida útil")]
    public int? AniosVidaUtil { get; set; }

    [Display(Name = "Depreciación anual")]
    public decimal? ValorDepreciacionAnual { get; set; }

    [StringLength(50, ErrorMessage = "El número de compra no puede superar los 50 caracteres.")]
    [Display(Name = "No. de compras")]
    public string? NumeroCompra { get; set; }

    [StringLength(150, ErrorMessage = "El nombre del proveedor no puede superar los 150 caracteres.")]
    [Display(Name = "Nombre de proveedor")]
    public string? NombreProveedor { get; set; }

    [Required(ErrorMessage = "El método de depreciación es obligatorio.")]
    [Display(Name = "Método de depreciación")]
    public string MetodoDepreciacion { get; set; } = DepreciacionCalculadora.MetodoLineaRecta;
}

/// <summary>Fila del historial de cálculos de depreciación guardados.</summary>
public sealed class DepreciacionListadoDto
{
    public int Id { get; set; }

    public string CodigoActivo { get; set; } = string.Empty;

    public string? DescripcionActivo { get; set; }

    /// <summary>Datos actuales del activo en el catálogo (para identificarlo en la ficha).</summary>
    public string? CodigoInventarioActivo { get; set; }

    public string? ModeloActivo { get; set; }

    public string? SerieActivo { get; set; }

    public DateTime FechaRegistro { get; set; }

    public DateTime? FechaAdquisicion { get; set; }

    public decimal ValorAdquisicion { get; set; }

    /// <summary>Valor residual o de salvamento registrado en el cálculo.</summary>
    public decimal ValorResidual { get; set; }

    public DateTime FechaInicioDepreciacion { get; set; }

    public DateTime? FechaFinalDepreciacion { get; set; }

    public decimal TasaDepreciacion { get; set; }

    /// <summary>Porcentaje del costo que se recupera al final de la vida útil.</summary>
    public decimal PorcentajeResidual { get; set; }

    public int AniosVidaUtil { get; set; }

    public decimal? ValorDepreciacionAnual { get; set; }

    public string? NumeroCompra { get; set; }

    public string? NombreProveedor { get; set; }

    public string MetodoDepreciacion { get; set; } = string.Empty;

    public string? RegistradoPor { get; set; }
}
