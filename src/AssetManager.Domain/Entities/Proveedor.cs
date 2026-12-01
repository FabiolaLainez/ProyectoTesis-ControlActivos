using AssetManager.Domain.Common;

namespace AssetManager.Domain.Entities;

/// <summary>Proveedor de activos o suministros (catálogo).</summary>
public sealed class Proveedor : IAuditable
{
    public int Id { get; set; }

    public string Nombre { get; set; } = string.Empty;
}
