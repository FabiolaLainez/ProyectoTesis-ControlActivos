using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Usuarios;

namespace AssetManager.Web.Models;

public sealed class UsuariosIndexViewModel
{
    public PagedResult<UsuarioListadoDto> Resultado { get; init; } =
        PagedResult<UsuarioListadoDto>.Vacio();

    public UsuarioFiltro Filtro { get; init; } = new();
}

public sealed class UsuarioCrearViewModel
{
    public UsuarioCrearDto Usuario { get; init; } = new();

    public IReadOnlyList<string> RolesDisponibles { get; init; } = [];
}
