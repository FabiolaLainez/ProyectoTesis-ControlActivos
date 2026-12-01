using AssetManager.Domain.Common;

namespace AssetManager.Domain.Entities;

/// <summary>Línea de activos: agrupación funcional del catálogo (catálogo).</summary>
public sealed class Linea : IAuditable
{
    public int Id { get; set; }

    public string Nombre { get; set; } = string.Empty;
}
