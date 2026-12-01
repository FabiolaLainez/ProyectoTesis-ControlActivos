using AssetManager.Application.Interfaces;

namespace AssetManager.Infrastructure.Services;

/// <summary>
/// Versión global de la caché de permisos. Al incrementarla, todas las claves anteriores quedan obsoletas.
/// Se usa porque un cambio de permisos de un rol afecta a todos sus usuarios.
/// </summary>
public sealed class PermisoCacheVersion
{
    private long _valor;

    public long Actual => Interlocked.Read(ref _valor);

    public void Incrementar() => Interlocked.Increment(ref _valor);
}
