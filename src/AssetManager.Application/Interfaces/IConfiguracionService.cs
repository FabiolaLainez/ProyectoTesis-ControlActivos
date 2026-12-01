using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Configuracion;

namespace AssetManager.Application.Interfaces;

public interface IConfiguracionService
{
    Task<ConfiguracionGeneralDto> ObtenerAsync(CancellationToken cancellationToken = default);

    Task<ResultadoOperacion> GuardarAsync(ConfiguracionGeneralDto dto, CancellationToken cancellationToken = default);

    void InvalidarCache();
}
