namespace AssetManager.Domain.Common;

/// <summary>
/// Marca una entidad para que sus cambios sean registrados automáticamente en la auditoría.
/// Las entidades de fases futuras (Activo, Categoria, etc.) podrán implementar esta interfaz.
/// </summary>
public interface IAuditable
{
}
