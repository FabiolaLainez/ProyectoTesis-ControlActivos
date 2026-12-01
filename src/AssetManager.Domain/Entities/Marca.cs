using AssetManager.Domain.Common;

namespace AssetManager.Domain.Entities;

/// <summary>Marca de un activo (catálogo).</summary>
public sealed class Marca : IAuditable
{
    public int Id { get; set; }

    public string Nombre { get; set; } = string.Empty;
}
