namespace AssetManager.Application.Interfaces;

/// <summary>Resuelve y cachea en memoria los permisos efectivos de cada usuario.</summary>
public interface IPermisoService
{
    Task<IReadOnlySet<string>> ObtenerPermisosAsync(string usuarioId, CancellationToken cancellationToken = default);

    Task<bool> TienePermisoAsync(string usuarioId, string clave, CancellationToken cancellationToken = default);

    /// <summary>Invalida la caché de permisos de todos los usuarios (cambios de roles o de la matriz de permisos).</summary>
    void InvalidarTodos();
}
