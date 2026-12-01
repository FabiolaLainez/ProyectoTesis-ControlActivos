using AssetManager.Application.Interfaces;
using AssetManager.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace AssetManager.Infrastructure.Services;

public sealed class PermisoService : IPermisoService
{
    private static readonly TimeSpan DuracionCache = TimeSpan.FromHours(8);
    private readonly ApplicationDbContext _dbContext;
    private readonly IMemoryCache _cache;
    private readonly PermisoCacheVersion _version;

    public PermisoService(ApplicationDbContext dbContext, IMemoryCache cache, PermisoCacheVersion version)
    {
        _dbContext = dbContext;
        _cache = cache;
        _version = version;
    }

    public async Task<IReadOnlySet<string>> ObtenerPermisosAsync(
        string usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(usuarioId))
        {
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        var claveCache = $"permisos:{_version.Actual}:{usuarioId}";

        if (_cache.TryGetValue(claveCache, out HashSet<string>? permisosCacheados) && permisosCacheados is not null)
        {
            return permisosCacheados;
        }

        var claves = await (
                from usuarioRol in _dbContext.UserRoles
                join rolPermiso in _dbContext.RolesPermisos on usuarioRol.RoleId equals rolPermiso.RolId
                join permiso in _dbContext.Permisos on rolPermiso.PermisoId equals permiso.Id
                where usuarioRol.UserId == usuarioId
                select permiso.Clave)
            .Distinct()
            .ToListAsync(cancellationToken);

        var permisos = new HashSet<string>(claves, StringComparer.OrdinalIgnoreCase);
        _cache.Set(claveCache, permisos, DuracionCache);
        return permisos;
    }

    public async Task<bool> TienePermisoAsync(
        string usuarioId,
        string clave,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(clave))
        {
            return false;
        }

        var permisos = await ObtenerPermisosAsync(usuarioId, cancellationToken);
        return permisos.Contains(clave);
    }

    public void InvalidarTodos() => _version.Incrementar();
}
