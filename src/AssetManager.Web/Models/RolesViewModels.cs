using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Roles;

namespace AssetManager.Web.Models;

public sealed class RolesIndexViewModel
{
    public PagedResult<RolListadoDto> Resultado { get; init; } =
        PagedResult<RolListadoDto>.Vacio();

    public RolFiltro Filtro { get; init; } = new();
}

public sealed class RolFormViewModel
{
    public RolEditarDto Rol { get; init; } = new();

    public IReadOnlyList<PermisoGrupoDto> Matriz { get; init; } = [];

    public bool EsEdicion => !string.IsNullOrWhiteSpace(Rol.Id);
}
