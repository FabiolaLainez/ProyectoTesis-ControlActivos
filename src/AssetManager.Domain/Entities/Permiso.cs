namespace AssetManager.Domain.Entities;

public sealed class Permiso
{
    public int Id { get; set; }

    /// <summary>Clave única con formato "Modulo.Accion", por ejemplo "Activos.Crear".</summary>
    public string Clave { get; set; } = string.Empty;

    public string Modulo { get; set; } = string.Empty;

    public string Accion { get; set; } = string.Empty;

    public string Descripcion { get; set; } = string.Empty;

    public ICollection<RolPermiso> RolesPermisos { get; set; } = new List<RolPermiso>();
}
