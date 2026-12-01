using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Roles;
using AssetManager.Application.Interfaces;
using AssetManager.Domain.Entities;
using AssetManager.Domain.Security;
using AssetManager.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace AssetManager.Infrastructure.Services;

public sealed class RolService : IRolService
{
    private static readonly IReadOnlyDictionary<string, int> OrdenAcciones =
        new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            [AccionesPermiso.Ver] = 0,
            [AccionesPermiso.Crear] = 1,
            [AccionesPermiso.Editar] = 2,
            [AccionesPermiso.Eliminar] = 3
        };

    private static readonly IReadOnlyDictionary<string, int> OrdenModulos =
        ModulosPermiso.Todos
            .Select((modulo, indice) => (modulo, indice))
            .ToDictionary(par => par.modulo, par => par.indice, StringComparer.Ordinal);

    private readonly ApplicationDbContext _dbContext;
    private readonly RoleManager<Rol> _roleManager;
    private readonly IPermisoService _permisoService;

    public RolService(
        ApplicationDbContext dbContext,
        RoleManager<Rol> roleManager,
        IPermisoService permisoService)
    {
        _dbContext = dbContext;
        _roleManager = roleManager;
        _permisoService = permisoService;
    }

    public async Task<PagedResult<RolListadoDto>> ListarAsync(
        RolFiltro filtro,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(filtro.Page, 1);
        var pageSize = Math.Clamp(filtro.PageSize, 1, 100);

        var query = _dbContext.Roles.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filtro.Busqueda))
        {
            var termino = filtro.Busqueda.Trim();
            query = query.Where(r =>
                (r.Name != null && r.Name.Contains(termino))
                || (r.Descripcion != null && r.Descripcion.Contains(termino)));
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(r => r.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new RolListadoDto
            {
                Id = r.Id,
                Nombre = r.Name ?? string.Empty,
                Descripcion = r.Descripcion,
                CantidadUsuarios = _dbContext.UserRoles.Count(ur => ur.RoleId == r.Id),
                CantidadPermisos = _dbContext.RolesPermisos.Count(rp => rp.RolId == r.Id)
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<RolListadoDto>(items, page, pageSize, total);
    }

    public async Task<RolDetalleDto?> ObtenerAsync(string id, CancellationToken cancellationToken = default)
    {
        var rol = await _dbContext.Roles
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new RolDetalleDto
            {
                Id = r.Id,
                Nombre = r.Name ?? string.Empty,
                Descripcion = r.Descripcion
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (rol is null)
        {
            return null;
        }

        rol.Permisos = await (
                from rolPermiso in _dbContext.RolesPermisos
                join permiso in _dbContext.Permisos on rolPermiso.PermisoId equals permiso.Id
                where rolPermiso.RolId == id
                orderby permiso.Modulo, permiso.Accion
                select permiso.Clave)
            .ToListAsync(cancellationToken);

        rol.Usuarios = await (
                from usuarioRol in _dbContext.UserRoles
                join usuario in _dbContext.Users on usuarioRol.UserId equals usuario.Id
                where usuarioRol.RoleId == id
                orderby usuario.NombreCompleto
                select usuario.NombreCompleto)
            .ToListAsync(cancellationToken);

        return rol;
    }

    public async Task<RolEditarDto?> ObtenerParaEditarAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        var rol = await _dbContext.Roles
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new RolEditarDto
            {
                Id = r.Id,
                Nombre = r.Name ?? string.Empty,
                Descripcion = r.Descripcion
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (rol is null)
        {
            return null;
        }

        rol.PermisosSeleccionados = await _dbContext.RolesPermisos
            .AsNoTracking()
            .Where(rp => rp.RolId == id)
            .Select(rp => rp.PermisoId)
            .ToListAsync(cancellationToken);

        return rol;
    }

    public async Task<IReadOnlyList<PermisoGrupoDto>> ObtenerMatrizPermisosAsync(
        CancellationToken cancellationToken = default)
    {
        var permisos = await _dbContext.Permisos
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return permisos
            .GroupBy(p => p.Modulo)
            .OrderBy(grupo => OrdenModulos.GetValueOrDefault(grupo.Key, int.MaxValue))
            .ThenBy(grupo => grupo.Key, StringComparer.Ordinal)
            .Select(grupo => new PermisoGrupoDto
            {
                Modulo = grupo.Key,
                Permisos = grupo
                    .OrderBy(p => OrdenAcciones.GetValueOrDefault(p.Accion, int.MaxValue))
                    .ThenBy(p => p.Accion, StringComparer.Ordinal)
                    .Select(p => new PermisoItemDto
                    {
                        Id = p.Id,
                        Clave = p.Clave,
                        Accion = p.Accion,
                        Descripcion = p.Descripcion
                    })
                    .ToList()
            })
            .ToList();
    }

    public async Task<ResultadoOperacion> CrearAsync(
        RolEditarDto dto,
        CancellationToken cancellationToken = default)
    {
        var nombre = dto.Nombre.Trim();

        if (await _roleManager.RoleExistsAsync(nombre))
        {
            return ResultadoOperacion.Error("Ya existe un rol con ese nombre.");
        }

        var permisos = await ObtenerPermisosValidosAsync(dto.PermisosSeleccionados, cancellationToken);
        IDbContextTransaction? transaccion = null;

        try
        {
            if (_dbContext.Database.IsRelational())
            {
                transaccion = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
            }

            var rol = new Rol(nombre) { Descripcion = Normalizar(dto.Descripcion) };
            var resultado = await _roleManager.CreateAsync(rol);

            if (!resultado.Succeeded)
            {
                await DescartarTransaccionAsync(transaccion, cancellationToken);
                return ResultadoOperacion.Error(
                    "No se pudo crear el rol.",
                    resultado.Errors.Select(e => e.Description).ToList());
            }

            if (permisos.Count > 0)
            {
                _dbContext.RolesPermisos.AddRange(permisos.Select(permisoId => new RolPermiso
                {
                    RolId = rol.Id,
                    PermisoId = permisoId
                }));

                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            if (transaccion is not null)
            {
                await transaccion.CommitAsync(cancellationToken);
            }
        }
        catch
        {
            await DescartarTransaccionAsync(transaccion, cancellationToken);
            throw;
        }
        finally
        {
            if (transaccion is not null)
            {
                await transaccion.DisposeAsync();
            }
        }

        _permisoService.InvalidarTodos();
        return ResultadoOperacion.Ok("Rol creado correctamente.");
    }

    public async Task<ResultadoOperacion> ActualizarAsync(
        RolEditarDto dto,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Id))
        {
            return ResultadoOperacion.Error("El rol es obligatorio.");
        }

        var rol = await _roleManager.FindByIdAsync(dto.Id);

        if (rol is null)
        {
            return ResultadoOperacion.Error("El rol no existe.");
        }

        var nombre = dto.Nombre.Trim();
        var esAdministrador = string.Equals(
            rol.Name, RolesSistema.Administrador, StringComparison.OrdinalIgnoreCase);

        if (esAdministrador
            && !string.Equals(nombre, RolesSistema.Administrador, StringComparison.OrdinalIgnoreCase))
        {
            return ResultadoOperacion.Error("El rol Administrador no puede renombrarse.");
        }

        if (!string.Equals(rol.Name, nombre, StringComparison.OrdinalIgnoreCase))
        {
            var existente = await _roleManager.FindByNameAsync(nombre);

            if (existente is not null && !string.Equals(existente.Id, rol.Id, StringComparison.Ordinal))
            {
                return ResultadoOperacion.Error("Ya existe otro rol con ese nombre.");
            }
        }

        var permisos = await ObtenerPermisosValidosAsync(dto.PermisosSeleccionados, cancellationToken);

        if (esAdministrador)
        {
            var todosLosPermisos = await _dbContext.Permisos
                .AsNoTracking()
                .Select(p => p.Id)
                .ToListAsync(cancellationToken);

            if (todosLosPermisos.Except(permisos).Any())
            {
                return ResultadoOperacion.Error(
                    "El rol Administrador debe conservar todos los permisos del sistema.");
            }
        }

        IDbContextTransaction? transaccion = null;

        try
        {
            if (_dbContext.Database.IsRelational())
            {
                transaccion = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
            }

            rol.Name = nombre;
            rol.Descripcion = Normalizar(dto.Descripcion);

            var resultado = await _roleManager.UpdateAsync(rol);

            if (!resultado.Succeeded)
            {
                await DescartarTransaccionAsync(transaccion, cancellationToken);
                return ResultadoOperacion.Error(
                    "No se pudo actualizar el rol.",
                    resultado.Errors.Select(e => e.Description).ToList());
            }

            var permisosActuales = await _dbContext.RolesPermisos
                .Where(rp => rp.RolId == rol.Id)
                .ToListAsync(cancellationToken);

            var quitar = permisosActuales
                .Where(rp => !permisos.Contains(rp.PermisoId))
                .ToList();

            var agregar = permisos
                .Except(permisosActuales.Select(rp => rp.PermisoId))
                .Select(permisoId => new RolPermiso { RolId = rol.Id, PermisoId = permisoId })
                .ToList();

            if (quitar.Count > 0)
            {
                _dbContext.RolesPermisos.RemoveRange(quitar);
            }

            if (agregar.Count > 0)
            {
                _dbContext.RolesPermisos.AddRange(agregar);
            }

            if (quitar.Count > 0 || agregar.Count > 0)
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            if (transaccion is not null)
            {
                await transaccion.CommitAsync(cancellationToken);
            }
        }
        catch
        {
            await DescartarTransaccionAsync(transaccion, cancellationToken);
            throw;
        }
        finally
        {
            if (transaccion is not null)
            {
                await transaccion.DisposeAsync();
            }
        }

        _permisoService.InvalidarTodos();
        return ResultadoOperacion.Ok("Rol actualizado correctamente.");
    }

    public async Task<IReadOnlyList<string>> ObtenerNombresAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Roles
            .AsNoTracking()
            .OrderBy(r => r.Name)
            .Select(r => r.Name!)
            .ToListAsync(cancellationToken);
    }

    private async Task<List<int>> ObtenerPermisosValidosAsync(
        IEnumerable<int>? permisosSeleccionados,
        CancellationToken cancellationToken)
    {
        var ids = (permisosSeleccionados ?? []).Distinct().ToList();

        if (ids.Count == 0)
        {
            return [];
        }

        return await _dbContext.Permisos
            .AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .Select(p => p.Id)
            .ToListAsync(cancellationToken);
    }

    private static async Task DescartarTransaccionAsync(
        IDbContextTransaction? transaccion,
        CancellationToken cancellationToken)
    {
        if (transaccion is not null)
        {
            await transaccion.RollbackAsync(cancellationToken);
        }
    }

    private static string? Normalizar(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
