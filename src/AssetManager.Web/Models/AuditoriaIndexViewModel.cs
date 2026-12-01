using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Auditoria;

namespace AssetManager.Web.Models;

public sealed class AuditoriaIndexViewModel
{
    public PagedResult<AuditoriaListadoDto> Resultado { get; init; } =
        PagedResult<AuditoriaListadoDto>.Vacio();

    public AuditoriaFiltro Filtro { get; init; } = new();

    public AuditoriaOpcionesFiltroDto Opciones { get; init; } = new();
}
