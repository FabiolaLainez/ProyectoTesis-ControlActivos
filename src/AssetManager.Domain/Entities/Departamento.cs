using AssetManager.Domain.Common;

namespace AssetManager.Domain.Entities;

/// <summary>Departamento o centro de costos al que pertenece un activo (catálogo).</summary>
public sealed class Departamento : IAuditable
{
    public int Id { get; set; }

    public string Nombre { get; set; } = string.Empty;

    /// <summary>Cuenta de departamento (número de cuenta propio); opcional.</summary>
    public string? CuentaDepartamento { get; set; }
}
