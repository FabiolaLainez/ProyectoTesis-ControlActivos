using AssetManager.Domain.Common;

namespace AssetManager.Domain.Entities;

/// <summary>Departamento o centro de costos al que pertenece un activo (catálogo).</summary>
public sealed class Departamento : IAuditable
{
    public int Id { get; set; }

    public string Nombre { get; set; } = string.Empty;

    /// <summary>Cuenta contable asociada al departamento; opcional.</summary>
    public string? CuentaContable { get; set; }
}
