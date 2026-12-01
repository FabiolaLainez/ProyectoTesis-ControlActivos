using AssetManager.Domain.Common;

namespace AssetManager.Domain.Entities;

/// <summary>
/// Activo fijo del catálogo. Los cambios se registran automáticamente en la
/// auditoría porque implementa <see cref="IAuditable"/>.
/// </summary>
public sealed class Activo : IAuditable
{
    public int Id { get; set; }

    public string Codigo { get; set; } = string.Empty;

    public string CodigoInventario { get; set; } = string.Empty;

    public string DescripcionEquipo { get; set; } = string.Empty;

    public string? Unidad { get; set; }

    public string CentroCostosDepartamento { get; set; } = string.Empty;

    public string Ubicacion { get; set; } = string.Empty;

    public string? Modelo { get; set; }

    public string? Serie { get; set; }

    public string Marca { get; set; } = string.Empty;

    public string Estado { get; set; } = string.Empty;

    public string Linea { get; set; } = string.Empty;

    public string Tipo { get; set; } = string.Empty;

    public string Responsable { get; set; } = string.Empty;

    public string? NumeroFactura { get; set; }

    public DateTime? FechaFactura { get; set; }

    public string? NombreProveedor { get; set; }

    /// <summary>
    /// Ruta relativa del PDF de la factura (un archivo por activo), vacía
    /// cuando el activo no tiene factura adjunta.
    /// </summary>
    public string? FacturaPdfPath { get; set; }

    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

    public DateTime FechaModificacion { get; set; } = DateTime.UtcNow;

    public ICollection<ActivoImagen> Imagenes { get; set; } = new List<ActivoImagen>();
}
