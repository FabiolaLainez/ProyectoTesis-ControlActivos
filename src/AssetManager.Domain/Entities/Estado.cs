using AssetManager.Domain.Common;

namespace AssetManager.Domain.Entities;

/// <summary>Estado operativo de un activo (catálogo).</summary>
public sealed class Estado : IAuditable
{
    public int Id { get; set; }

    public string Nombre { get; set; } = string.Empty;
}
