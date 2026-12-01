using System.ComponentModel.DataAnnotations;

namespace AssetManager.Application.Dtos.Roles;

public sealed class RolFiltro
{
    public string? Busqueda { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 10;
}

public sealed class RolListadoDto
{
    public string Id { get; set; } = string.Empty;

    public string Nombre { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    public int CantidadUsuarios { get; set; }

    public int CantidadPermisos { get; set; }
}

public sealed class RolDetalleDto
{
    public string Id { get; set; } = string.Empty;

    public string Nombre { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    public IReadOnlyList<string> Permisos { get; set; } = [];

    public IReadOnlyList<string> Usuarios { get; set; } = [];
}

public sealed class RolEditarDto
{
    public string? Id { get; set; }

    [Required(ErrorMessage = "El nombre del rol es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar los 100 caracteres.")]
    [Display(Name = "Nombre del rol")]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(250, ErrorMessage = "La descripción no puede superar los 250 caracteres.")]
    [Display(Name = "Descripción")]
    public string? Descripcion { get; set; }

    [Display(Name = "Permisos")]
    public List<int> PermisosSeleccionados { get; set; } = [];
}

public sealed class PermisoGrupoDto
{
    public string Modulo { get; set; } = string.Empty;

    public List<PermisoItemDto> Permisos { get; set; } = [];
}

public sealed class PermisoItemDto
{
    public int Id { get; set; }

    public string Clave { get; set; } = string.Empty;

    public string Accion { get; set; } = string.Empty;

    public string Descripcion { get; set; } = string.Empty;
}
