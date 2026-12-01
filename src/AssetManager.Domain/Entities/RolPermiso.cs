using AssetManager.Domain.Common;

namespace AssetManager.Domain.Entities;

/// <summary>Relación N:M entre roles y permisos. Sus altas y bajas quedan auditadas.</summary>
public sealed class RolPermiso : IAuditable
{
    public string RolId { get; set; } = string.Empty;

    public Rol Rol { get; set; } = null!;

    public int PermisoId { get; set; }

    public Permiso Permiso { get; set; } = null!;
}
