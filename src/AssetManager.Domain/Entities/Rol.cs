using AssetManager.Domain.Common;
using Microsoft.AspNetCore.Identity;

namespace AssetManager.Domain.Entities;

public sealed class Rol : IdentityRole, IAuditable
{
    public Rol()
    {
    }

    public Rol(string nombre) : base(nombre)
    {
    }

    public string? Descripcion { get; set; }

    public ICollection<RolPermiso> RolesPermisos { get; set; } = new List<RolPermiso>();
}
