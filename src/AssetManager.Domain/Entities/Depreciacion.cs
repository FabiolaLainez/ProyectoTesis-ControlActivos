using AssetManager.Domain.Common;

namespace AssetManager.Domain.Entities;

/// <summary>
/// Cálculo de depreciación guardado. Es un registro histórico: conserva una copia de
/// los datos del activo al momento del cálculo, por lo que no tiene clave foránea y
/// sobrevive a futuras modificaciones del activo.
/// </summary>
public sealed class Depreciacion : IAuditable
{
    public int Id { get; set; }

    public string CodigoActivo { get; set; } = string.Empty;

    public string? DescripcionActivo { get; set; }

    public DateTime? FechaAdquisicion { get; set; }

    public decimal ValorAdquisicion { get; set; }

    /// <summary>Valor residual o de salvamento al final de la vida útil.</summary>
    public decimal ValorResidual { get; set; }

    public DateTime FechaInicioDepreciacion { get; set; }

    public DateTime? FechaFinalDepreciacion { get; set; }

    /// <summary>Tasa de depreciación expresada en porcentaje.</summary>
    public decimal TasaDepreciacion { get; set; }

    /// <summary>Porcentaje del costo que se recupera al final de la vida útil.</summary>
    public decimal PorcentajeResidual { get; set; }

    public int AniosVidaUtil { get; set; }

    /// <summary>Depreciación anual: (valor de adquisición − residual) ÷ años.</summary>
    public decimal? ValorDepreciacionAnual { get; set; }

    public string? NumeroCompra { get; set; }

    public string? NombreProveedor { get; set; }

    /// <summary>
    /// Periodicidad del cálculo. La depreciación mensual se eliminó: el valor
    /// siempre se fija en <c>Anual</c> y ya no se captura ni se muestra.
    /// </summary>
    public string TipoDepreciacion { get; set; } = string.Empty;

    public string MetodoDepreciacion { get; set; } = string.Empty;

    public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;

    /// <summary>Nombre del usuario que registró el cálculo.</summary>
    public string? RegistradoPor { get; set; }
}
