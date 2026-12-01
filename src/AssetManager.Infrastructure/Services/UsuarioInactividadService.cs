using AssetManager.Application.Dtos.Auditoria;
using AssetManager.Application.Interfaces;
using AssetManager.Domain.Entities;
using AssetManager.Domain.Security;
using AssetManager.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace AssetManager.Infrastructure.Services;

/// <summary>
/// Desactiva automáticamente las cuentas sin accesos durante los días configurados.
/// Nunca desactiva a los usuarios con el rol Administrador.
/// </summary>
public sealed class UsuarioInactividadService : IUsuarioInactividadService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IConfiguration _configuration;
    private readonly IAuditoriaService _auditoriaService;

    public UsuarioInactividadService(
        ApplicationDbContext dbContext,
        IConfiguration configuration,
        IAuditoriaService auditoriaService)
    {
        _dbContext = dbContext;
        _configuration = configuration;
        _auditoriaService = auditoriaService;
    }

    public async Task<int> DesactivarInactivosAsync(CancellationToken cancellationToken = default)
    {
        var dias = Math.Max(_configuration.GetValue("Seguridad:DiasInactividad", 90), 1);
        var limite = DateTime.UtcNow.AddDays(-dias);

        var rolAdministradorId = await _dbContext.Roles
            .AsNoTracking()
            .Where(rol => rol.Name == RolesSistema.Administrador)
            .Select(rol => rol.Id)
            .FirstOrDefaultAsync(cancellationToken);

        var consulta = _dbContext.Users
            .AsNoTracking()
            .Where(usuario =>
                usuario.Activo
                && (usuario.UltimoAcceso ?? usuario.FechaCreacion) < limite);

        if (!string.IsNullOrWhiteSpace(rolAdministradorId))
        {
            consulta = consulta.Where(usuario =>
                !_dbContext.UserRoles.Any(usuarioRol =>
                    usuarioRol.UserId == usuario.Id && usuarioRol.RoleId == rolAdministradorId));
        }

        var candidatos = await consulta
            .Select(usuario => new
            {
                usuario.Id,
                usuario.NombreCompleto,
                usuario.Email,
                usuario.UltimoAcceso,
                usuario.FechaCreacion
            })
            .ToListAsync(cancellationToken);

        var desactivados = 0;

        foreach (var usuario in candidatos)
        {
            var selloSeguridad = Guid.NewGuid().ToString();
            var filas = await _dbContext.Users
                .Where(actual => actual.Id == usuario.Id && actual.Activo)
                .ExecuteUpdateAsync(
                    actualizacion => actualizacion
                        .SetProperty(actual => actual.Activo, false)
                        .SetProperty(actual => actual.DesactivadoPorInactividad, true)
                        .SetProperty(actual => actual.SecurityStamp, selloSeguridad),
                    cancellationToken);

            if (filas == 0)
            {
                continue;
            }

            desactivados++;

            await _auditoriaService.RegistrarAsync(
                new RegistroAuditoria(
                    AccionesAuditoria.Editar,
                    nameof(ApplicationUser),
                    usuario.Id,
                    Notas: $"Desactivación automática por inactividad ({dias} días sin acceso)",
                    UsuarioNombre: "Sistema"),
                cancellationToken);
        }

        return desactivados;
    }
}
