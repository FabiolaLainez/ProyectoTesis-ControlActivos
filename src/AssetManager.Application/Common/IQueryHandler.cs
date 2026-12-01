namespace AssetManager.Application.Common;

/// <summary>
/// Contrato mínimo para manejar una consulta (query) de aplicación: recibe la
/// petición y devuelve su resultado. No conoce HTTP, vistas ni permisos.
/// </summary>
/// <typeparam name="TQuery">Datos de entrada de la consulta.</typeparam>
/// <typeparam name="TResult">Resultado de la consulta.</typeparam>
public interface IQueryHandler<in TQuery, TResult>
{
    Task<TResult> HandleAsync(TQuery query, CancellationToken cancellationToken = default);
}
