using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Auditoria;
using AssetManager.Application.Interfaces;
using AssetManager.Domain.Entities;
using AssetManager.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AssetManager.Infrastructure.Services;

public sealed class AuditoriaService : IAuditoriaService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;

    public AuditoriaService(ApplicationDbContext dbContext, ICurrentUserService currentUser)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task RegistrarAsync(RegistroAuditoria registro, CancellationToken cancellationToken = default)
    {
        var log = new AuditoriaLog
        {
            UsuarioId = registro.UsuarioId ?? _currentUser.UsuarioId,
            UsuarioNombre = registro.UsuarioNombre ?? _currentUser.Nombre ?? "Sistema",
            Accion = registro.Accion,
            Entidad = registro.Entidad,
            EntidadId = registro.EntidadId,
            DatosAntes = registro.DatosAntes,
            DatosDespues = registro.DatosDespues,
            Fecha = DateTime.UtcNow,
            Ip = _currentUser.Ip ?? string.Empty,
            Notas = registro.Notas
        };

        _dbContext.AuditoriaLogs.Add(log);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<AuditoriaListadoDto>> BuscarAsync(
        AuditoriaFiltro filtro,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(filtro.Page, 1);
        var pageSize = Math.Clamp(filtro.PageSize, 1, 100);

        var query = _dbContext.AuditoriaLogs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filtro.Usuario))
        {
            var usuario = filtro.Usuario.Trim();
            query = query.Where(a => a.UsuarioNombre.Contains(usuario));
        }

        if (!string.IsNullOrWhiteSpace(filtro.Entidad))
        {
            var entidad = filtro.Entidad.Trim();
            query = query.Where(a => a.Entidad == entidad);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Accion))
        {
            var accion = filtro.Accion.Trim();
            query = query.Where(a => a.Accion == accion);
        }

        if (filtro.Desde.HasValue)
        {
            var desde = DateTime.SpecifyKind(filtro.Desde.Value.Date, DateTimeKind.Utc);
            query = query.Where(a => a.Fecha >= desde);
        }

        if (filtro.Hasta.HasValue)
        {
            var hasta = DateTime.SpecifyKind(filtro.Hasta.Value.Date.AddDays(1), DateTimeKind.Utc);
            query = query.Where(a => a.Fecha < hasta);
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(a => a.Fecha)
            .ThenByDescending(a => a.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AuditoriaListadoDto
            {
                Id = a.Id,
                UsuarioId = a.UsuarioId,
                UsuarioNombre = a.UsuarioNombre,
                Accion = a.Accion,
                Entidad = a.Entidad,
                EntidadId = a.EntidadId,
                Fecha = a.Fecha,
                Ip = a.Ip,
                Notas = a.Notas,
                DatosAntes = a.DatosAntes,
                DatosDespues = a.DatosDespues
            })
            .ToListAsync(cancellationToken);

        foreach (var item in items)
        {
            item.DatosAntesLegible = JsonLegible.Formatear(item.DatosAntes);
            item.DatosDespuesLegible = JsonLegible.Formatear(item.DatosDespues);
        }

        return new PagedResult<AuditoriaListadoDto>(items, page, pageSize, total);
    }

    public async Task<AuditoriaOpcionesFiltroDto> ObtenerOpcionesAsync(CancellationToken cancellationToken = default)
    {
        var usuarios = await _dbContext.AuditoriaLogs.AsNoTracking()
            .Select(a => a.UsuarioNombre)
            .Distinct()
            .OrderBy(nombre => nombre)
            .ToListAsync(cancellationToken);

        var entidades = await _dbContext.AuditoriaLogs.AsNoTracking()
            .Select(a => a.Entidad)
            .Distinct()
            .OrderBy(entidad => entidad)
            .ToListAsync(cancellationToken);

        var accionesRegistradas = await _dbContext.AuditoriaLogs.AsNoTracking()
            .Select(a => a.Accion)
            .Distinct()
            .ToListAsync(cancellationToken);

        var acciones = accionesRegistradas
            .Union(AccionesAuditoria.Todas, StringComparer.OrdinalIgnoreCase)
            .OrderBy(accion => accion, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new AuditoriaOpcionesFiltroDto
        {
            Usuarios = usuarios,
            Entidades = entidades,
            Acciones = acciones
        };
    }
}
