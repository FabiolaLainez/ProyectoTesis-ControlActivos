using System.Text.Encodings.Web;
using System.Text.Json;
using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Auditoria;
using AssetManager.Application.Dtos.Usuarios;
using AssetManager.Application.Interfaces;
using AssetManager.Domain.Entities;
using AssetManager.Domain.Security;
using AssetManager.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AssetManager.Infrastructure.Services;

public sealed class UsuarioService : IUsuarioService
{
    private static readonly JsonSerializerOptions OpcionesJson = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly ApplicationDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IPermisoService _permisoService;
    private readonly IAuditoriaService _auditoriaService;
    private readonly ICurrentUserService _currentUser;

    public UsuarioService(
        ApplicationDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        IPermisoService permisoService,
        IAuditoriaService auditoriaService,
        ICurrentUserService currentUser)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _permisoService = permisoService;
        _auditoriaService = auditoriaService;
        _currentUser = currentUser;
    }

    public async Task<PagedResult<UsuarioListadoDto>> BuscarAsync(
        UsuarioFiltro filtro,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(filtro.Page, 1);
        var pageSize = Math.Clamp(filtro.PageSize, 1, 100);

        var query = _dbContext.Users.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filtro.Busqueda))
        {
            var termino = filtro.Busqueda.Trim();
            query = query.Where(u =>
                u.NombreCompleto.Contains(termino)
                || (u.Email != null && u.Email.Contains(termino)));
        }

        if (filtro.Activo.HasValue)
        {
            query = query.Where(u => u.Activo == filtro.Activo.Value);
        }

        var total = await query.CountAsync(cancellationToken);

        var usuarios = await query
            .OrderBy(u => u.NombreCompleto)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new
            {
                u.Id,
                u.NombreCompleto,
                u.Email,
                u.Activo,
                u.FechaCreacion,
                u.UltimoAcceso
            })
            .ToListAsync(cancellationToken);

        var idsPagina = usuarios.Select(u => u.Id).ToList();
        var rolesPorUsuario = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        if (idsPagina.Count > 0)
        {
            var roles = await (
                    from usuarioRol in _dbContext.UserRoles
                    join rol in _dbContext.Roles on usuarioRol.RoleId equals rol.Id
                    where idsPagina.Contains(usuarioRol.UserId)
                    select new { usuarioRol.UserId, RolNombre = rol.Name })
                .ToListAsync(cancellationToken);

            rolesPorUsuario = roles
                .Where(r => r.RolNombre is not null)
                .GroupBy(r => r.UserId)
                .ToDictionary(
                    grupo => grupo.Key,
                    grupo => grupo.Select(r => r.RolNombre!).OrderBy(nombre => nombre).ToList(),
                    StringComparer.Ordinal);
        }

        var items = usuarios.Select(u => new UsuarioListadoDto
        {
            Id = u.Id,
            NombreCompleto = u.NombreCompleto,
            Email = u.Email ?? string.Empty,
            Activo = u.Activo,
            FechaCreacion = u.FechaCreacion,
            UltimoAcceso = u.UltimoAcceso,
            Roles = rolesPorUsuario.GetValueOrDefault(u.Id, [])
        }).ToList();

        return new PagedResult<UsuarioListadoDto>(items, page, pageSize, total);
    }

    public async Task<UsuarioDetalleDto?> ObtenerAsync(string id, CancellationToken cancellationToken = default)
    {
        var usuario = await _dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => new
            {
                u.Id,
                u.NombreCompleto,
                u.Email,
                u.Activo,
                u.FechaCreacion,
                u.UltimoAcceso,
                u.LockoutEnd,
                u.DebeCambiarPassword,
                u.DesactivadoPorInactividad
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (usuario is null)
        {
            return null;
        }

        var roles = await _userManager.GetRolesAsync(
            new ApplicationUser { Id = usuario.Id, UserName = usuario.Email });

        return new UsuarioDetalleDto
        {
            Id = usuario.Id,
            NombreCompleto = usuario.NombreCompleto,
            Email = usuario.Email ?? string.Empty,
            Activo = usuario.Activo,
            FechaCreacion = usuario.FechaCreacion,
            UltimoAcceso = usuario.UltimoAcceso,
            Bloqueado = usuario.LockoutEnd.HasValue && usuario.LockoutEnd.Value > DateTimeOffset.UtcNow,
            DebeCambiarPassword = usuario.DebeCambiarPassword,
            DesactivadoPorInactividad = usuario.DesactivadoPorInactividad,
            Roles = roles.OrderBy(r => r).ToList()
        };
    }

    public async Task<ResultadoOperacion> CrearAsync(
        UsuarioCrearDto dto,
        CancellationToken cancellationToken = default)
    {
        var email = dto.Email.Trim();
        var existente = await _userManager.FindByEmailAsync(email);

        if (existente is not null)
        {
            return ResultadoOperacion.Error("Ya existe un usuario con ese correo electrónico.");
        }

        var rol = (dto.Rol ?? string.Empty).Trim();

        if (rol.Length == 0)
        {
            return ResultadoOperacion.Error("Debe seleccionar un rol para el usuario.");
        }

        var rolesValidos = await ObtenerRolesExistentesAsync([rol], cancellationToken);

        if (rolesValidos.Count != 1)
        {
            return ResultadoOperacion.Error("El rol seleccionado no existe.");
        }

        var usuario = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            NombreCompleto = dto.NombreCompleto.Trim(),
            Activo = dto.Activo,
            FechaCreacion = DateTime.UtcNow,
            DebeCambiarPassword = true,
            LockoutEnabled = true
        };

        // La cuenta se crea sin contraseña: el usuario la define en «Primer acceso».
        var resultado = await _userManager.CreateAsync(usuario);

        if (!resultado.Succeeded)
        {
            return ResultadoOperacion.Error(
                "No se pudo crear el usuario.",
                resultado.Errors.Select(e => e.Description).ToList());
        }

        var resultadoRol = await _userManager.AddToRoleAsync(usuario, rol);

        if (!resultadoRol.Succeeded)
        {
            return ResultadoOperacion.Error(
                "El usuario se creó, pero no se pudo asignar el rol.",
                resultadoRol.Errors.Select(e => e.Description).ToList());
        }

        await _auditoriaService.RegistrarAsync(new RegistroAuditoria(
            AccionesAuditoria.Editar,
            "UsuarioRoles",
            usuario.Id,
            DatosDespues: SerializarRoles([rol]),
            Notas: "Asignación inicial de rol"), cancellationToken);

        _permisoService.InvalidarTodos();
        return ResultadoOperacion.Ok(
            "Usuario creado correctamente. Debe ingresar a «Primer acceso» desde el inicio de sesión para crear su contraseña.");
    }

    public async Task<ResultadoOperacion> ActualizarAsync(
        UsuarioEditarDto dto,
        CancellationToken cancellationToken = default)
    {
        var usuario = await _userManager.FindByIdAsync(dto.Id);

        if (usuario is null)
        {
            return ResultadoOperacion.Error("El usuario no existe.");
        }

        if (!dto.Activo && string.Equals(dto.Id, _currentUser.UsuarioId, StringComparison.Ordinal))
        {
            return ResultadoOperacion.Error("No puede desactivar su propio usuario.");
        }

        var rolSolicitado = (dto.Rol ?? string.Empty).Trim();

        if (rolSolicitado.Length == 0)
        {
            return ResultadoOperacion.Error("Debe seleccionar un rol para el usuario.");
        }

        var rolesValidos = await ObtenerRolesExistentesAsync([rolSolicitado], cancellationToken);

        if (rolesValidos.Count != 1)
        {
            return ResultadoOperacion.Error("El rol seleccionado no existe.");
        }

        var rolesActuales = (await _userManager.GetRolesAsync(usuario)).ToList();
        var cambiaRol = rolesActuales.Count != 1
            || !string.Equals(rolesActuales[0], rolSolicitado, StringComparison.OrdinalIgnoreCase);

        if (cambiaRol
            && string.Equals(usuario.Id, _currentUser.UsuarioId, StringComparison.Ordinal)
            && rolesActuales.Contains(RolesSistema.Administrador, StringComparer.OrdinalIgnoreCase)
            && !string.Equals(rolSolicitado, RolesSistema.Administrador, StringComparison.OrdinalIgnoreCase))
        {
            return ResultadoOperacion.Error("No puede quitarse a sí mismo el rol Administrador.");
        }

        var email = dto.Email.Trim();

        if (!string.Equals(usuario.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            var existente = await _userManager.FindByEmailAsync(email);

            if (existente is not null && !string.Equals(existente.Id, usuario.Id, StringComparison.Ordinal))
            {
                return ResultadoOperacion.Error("Ya existe otro usuario con ese correo electrónico.");
            }

            usuario.Email = email;
            usuario.UserName = email;
        }

        var estabaActivo = usuario.Activo;

        usuario.NombreCompleto = dto.NombreCompleto.Trim();
        usuario.Activo = dto.Activo;

        // Un cambio manual del estado deja la cuenta fuera del flujo de reactivación por correo.
        if (dto.Activo || estabaActivo)
        {
            usuario.DesactivadoPorInactividad = false;
            LimpiarCodigoReactivacion(usuario);
        }

        var resultado = await _userManager.UpdateAsync(usuario);

        if (!resultado.Succeeded)
        {
            return ResultadoOperacion.Error(
                "No se pudo actualizar el usuario.",
                resultado.Errors.Select(e => e.Description).ToList());
        }

        if (cambiaRol)
        {
            if (rolesActuales.Count > 0)
            {
                var resultadoQuitar = await _userManager.RemoveFromRolesAsync(usuario, rolesActuales);

                if (!resultadoQuitar.Succeeded)
                {
                    return ResultadoOperacion.Error(
                        "No se pudo quitar el rol anterior del usuario.",
                        resultadoQuitar.Errors.Select(e => e.Description).ToList());
                }
            }

            var resultadoAgregar = await _userManager.AddToRoleAsync(usuario, rolSolicitado);

            if (!resultadoAgregar.Succeeded)
            {
                return ResultadoOperacion.Error(
                    "No se pudo asignar el nuevo rol al usuario.",
                    resultadoAgregar.Errors.Select(e => e.Description).ToList());
            }

            await _userManager.UpdateSecurityStampAsync(usuario);
            _permisoService.InvalidarTodos();

            await _auditoriaService.RegistrarAsync(new RegistroAuditoria(
                AccionesAuditoria.Editar,
                "UsuarioRoles",
                usuario.Id,
                SerializarRoles(rolesActuales),
                SerializarRoles([rolSolicitado]),
                "Cambio de rol del usuario"), cancellationToken);
        }

        if (!usuario.Activo)
        {
            await _userManager.UpdateSecurityStampAsync(usuario);
        }

        return ResultadoOperacion.Ok("Usuario actualizado correctamente.");
    }

    public async Task<ResultadoOperacion> CambiarActivoAsync(
        string id,
        bool activo,
        CancellationToken cancellationToken = default)
    {
        if (!activo && string.Equals(id, _currentUser.UsuarioId, StringComparison.Ordinal))
        {
            return ResultadoOperacion.Error("No puede desactivar su propio usuario.");
        }

        var usuario = await _userManager.FindByIdAsync(id);

        if (usuario is null)
        {
            return ResultadoOperacion.Error("El usuario no existe.");
        }

        usuario.Activo = activo;
        usuario.DesactivadoPorInactividad = false;
        LimpiarCodigoReactivacion(usuario);

        var resultado = await _userManager.UpdateAsync(usuario);

        if (!resultado.Succeeded)
        {
            return ResultadoOperacion.Error(
                "No se pudo cambiar el estado del usuario.",
                resultado.Errors.Select(e => e.Description).ToList());
        }

        if (!activo)
        {
            await _userManager.UpdateSecurityStampAsync(usuario);
        }

        return ResultadoOperacion.Ok(
            activo ? "Usuario activado correctamente." : "Usuario desactivado correctamente.");
    }

    public async Task<ResultadoOperacion> ResetPasswordAsync(
        ResetPasswordAdminDto dto,
        CancellationToken cancellationToken = default)
    {
        var usuario = await _userManager.FindByIdAsync(dto.UsuarioId);

        if (usuario is null)
        {
            return ResultadoOperacion.Error("El usuario no existe.");
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(usuario);
        var resultado = await _userManager.ResetPasswordAsync(usuario, token, dto.Password);

        if (!resultado.Succeeded)
        {
            return ResultadoOperacion.Error(
                "No se pudo restablecer la contraseña.",
                resultado.Errors.Select(e => e.Description).ToList());
        }

        usuario.DebeCambiarPassword = true;
        usuario.LockoutEnd = null;
        usuario.AccessFailedCount = 0;
        await _userManager.UpdateAsync(usuario);

        await _auditoriaService.RegistrarAsync(new RegistroAuditoria(
            AccionesAuditoria.Editar,
            nameof(ApplicationUser),
            usuario.Id,
            Notas: "Contraseña restablecida por un administrador"), cancellationToken);

        return ResultadoOperacion.Ok(
            "Contraseña restablecida correctamente. El usuario deberá cambiarla en su próximo inicio de sesión.");
    }

    public async Task<ResultadoOperacion> DesbloquearAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        var usuario = await _userManager.FindByIdAsync(id);

        if (usuario is null)
        {
            return ResultadoOperacion.Error("El usuario no existe.");
        }

        usuario.LockoutEnd = null;
        usuario.AccessFailedCount = 0;
        await _userManager.UpdateAsync(usuario);

        await _auditoriaService.RegistrarAsync(new RegistroAuditoria(
            AccionesAuditoria.Editar,
            nameof(ApplicationUser),
            usuario.Id,
            Notas: "Cuenta desbloqueada por un administrador"), cancellationToken);

        return ResultadoOperacion.Ok("La cuenta se desbloqueó correctamente.");
    }

    public async Task<IReadOnlyList<string>> ObtenerNombresRolesAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Roles
            .AsNoTracking()
            .OrderBy(r => r.Name)
            .Select(r => r.Name!)
            .ToListAsync(cancellationToken);
    }

    private async Task<List<string>> ObtenerRolesExistentesAsync(
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken)
    {
        if (roles.Count == 0)
        {
            return [];
        }

        var nombres = roles.ToList();

        return await _dbContext.Roles
            .AsNoTracking()
            .Where(r => r.Name != null && nombres.Contains(r.Name))
            .Select(r => r.Name!)
            .ToListAsync(cancellationToken);
    }

    private static void LimpiarCodigoReactivacion(ApplicationUser usuario)
    {
        usuario.CodigoReactivacionHash = null;
        usuario.CodigoReactivacionExpira = null;
        usuario.CodigoReactivacionIntentos = 0;
    }

    private static string SerializarRoles(IEnumerable<string> roles) =>
        JsonSerializer.Serialize(
            new { Roles = roles.OrderBy(rol => rol, StringComparer.OrdinalIgnoreCase).ToArray() },
            OpcionesJson);
}
