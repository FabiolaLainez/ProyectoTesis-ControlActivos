using AssetManager.Application.Dtos.Usuarios;
using AssetManager.Application.Interfaces;
using AssetManager.Domain.Security;
using AssetManager.Web.Extensions;
using AssetManager.Web.Models;
using AssetManager.Web.Security;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetManager.Web.Controllers;

[RequierePermiso(PermisosSistema.UsuariosVer)]
public sealed class UsuariosController : Controller
{
    private static readonly HashSet<int> TamanosPaginaPermitidos = [10, 20, 50];

    private readonly IUsuarioService _usuarioService;
    private readonly IValidator<UsuarioCrearDto> _crearValidator;
    private readonly IValidator<UsuarioEditarDto> _editarValidator;
    private readonly IValidator<ResetPasswordAdminDto> _resetPasswordValidator;

    public UsuariosController(
        IUsuarioService usuarioService,
        IValidator<UsuarioCrearDto> crearValidator,
        IValidator<UsuarioEditarDto> editarValidator,
        IValidator<ResetPasswordAdminDto> resetPasswordValidator)
    {
        _usuarioService = usuarioService;
        _crearValidator = crearValidator;
        _editarValidator = editarValidator;
        _resetPasswordValidator = resetPasswordValidator;
    }

    [HttpGet]
    public async Task<IActionResult> Index(UsuarioFiltro filtro, CancellationToken cancellationToken)
    {
        if (!TamanosPaginaPermitidos.Contains(filtro.PageSize))
        {
            filtro.PageSize = 10;
        }

        filtro.Page = Math.Max(filtro.Page, 1);

        var resultado = await _usuarioService.BuscarAsync(filtro, cancellationToken);

        return View(new UsuariosIndexViewModel
        {
            Resultado = resultado,
            Filtro = filtro
        });
    }

    [HttpGet]
    public async Task<IActionResult> Detalle(string id, CancellationToken cancellationToken)
    {
        var usuario = await _usuarioService.ObtenerAsync(id, cancellationToken);

        if (usuario is null)
        {
            TempData["Error"] = "El usuario solicitado no existe.";
            return RedirectToAction(nameof(Index));
        }

        return View(usuario);
    }

    [Authorize(Roles = RolesSistema.Administrador)]
    [RequierePermiso(PermisosSistema.UsuariosCrear)]
    [HttpGet]
    public async Task<IActionResult> Crear(CancellationToken cancellationToken)
    {
        return View(await CrearModeloAsync(new UsuarioCrearDto(), cancellationToken));
    }

    [Authorize(Roles = RolesSistema.Administrador)]
    [RequierePermiso(PermisosSistema.UsuariosCrear)]
    [HttpPost]
    public async Task<IActionResult> Crear(
        UsuarioCrearDto usuario,
        CancellationToken cancellationToken)
    {
        if (!await this.ValidarAsync(_crearValidator, usuario, cancellationToken, prefijo: "Usuario"))
        {
            return View(await CrearModeloAsync(usuario, cancellationToken));
        }

        var resultado = await _usuarioService.CrearAsync(usuario, cancellationToken);

        if (!resultado.Exito)
        {
            ModelState.AddModelError(
                string.Empty,
                resultado.Mensaje ?? "No se pudo crear el usuario.");
            this.AgregarErrores(resultado.Errores);

            return View(await CrearModeloAsync(usuario, cancellationToken));
        }

        TempData["Exito"] = resultado.Mensaje;
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = RolesSistema.Administrador)]
    [RequierePermiso(PermisosSistema.UsuariosEditar)]
    [HttpGet]
    public async Task<IActionResult> Editar(string id, CancellationToken cancellationToken)
    {
        var usuario = await _usuarioService.ObtenerAsync(id, cancellationToken);

        if (usuario is null)
        {
            TempData["Error"] = "El usuario solicitado no existe.";
            return RedirectToAction(nameof(Index));
        }

        await CargarRolesAsync(cancellationToken);

        return View(new UsuarioEditarDto
        {
            Id = usuario.Id,
            NombreCompleto = usuario.NombreCompleto,
            Email = usuario.Email,
            Activo = usuario.Activo,
            Rol = usuario.Roles.FirstOrDefault() ?? string.Empty
        });
    }

    [Authorize(Roles = RolesSistema.Administrador)]
    [RequierePermiso(PermisosSistema.UsuariosEditar)]
    [HttpPost]
    public async Task<IActionResult> Editar(
        UsuarioEditarDto usuario,
        CancellationToken cancellationToken)
    {
        if (!await this.ValidarAsync(_editarValidator, usuario, cancellationToken))
        {
            await CargarRolesAsync(cancellationToken);
            return View(usuario);
        }

        var resultado = await _usuarioService.ActualizarAsync(usuario, cancellationToken);

        if (!resultado.Exito)
        {
            ModelState.AddModelError(
                string.Empty,
                resultado.Mensaje ?? "No se pudo actualizar el usuario.");
            this.AgregarErrores(resultado.Errores);

            await CargarRolesAsync(cancellationToken);
            return View(usuario);
        }

        TempData["Exito"] = resultado.Mensaje;
        return RedirectToAction(nameof(Detalle), new { id = usuario.Id });
    }

    [Authorize(Roles = RolesSistema.Administrador)]
    [RequierePermiso(PermisosSistema.UsuariosEditar)]
    [HttpPost]
    public async Task<IActionResult> CambiarEstado(
        string id,
        bool activo,
        CancellationToken cancellationToken)
    {
        var resultado = await _usuarioService.CambiarActivoAsync(id, activo, cancellationToken);

        if (resultado.Exito)
        {
            TempData["Exito"] = resultado.Mensaje;
        }
        else
        {
            TempData["Error"] = resultado.Mensaje;
        }

        return RedirectToAction(nameof(Detalle), new { id });
    }

    [Authorize(Roles = RolesSistema.Administrador)]
    [RequierePermiso(PermisosSistema.UsuariosEditar)]
    [HttpGet]
    public async Task<IActionResult> ResetPassword(string id, CancellationToken cancellationToken)
    {
        var usuario = await _usuarioService.ObtenerAsync(id, cancellationToken);

        if (usuario is null)
        {
            TempData["Error"] = "El usuario solicitado no existe.";
            return RedirectToAction(nameof(Index));
        }

        return View(new ResetPasswordAdminDto
        {
            UsuarioId = usuario.Id,
            NombreCompleto = usuario.NombreCompleto
        });
    }

    [Authorize(Roles = RolesSistema.Administrador)]
    [RequierePermiso(PermisosSistema.UsuariosEditar)]
    [HttpPost]
    public async Task<IActionResult> ResetPassword(
        ResetPasswordAdminDto datos,
        CancellationToken cancellationToken)
    {
        if (!await this.ValidarAsync(_resetPasswordValidator, datos, cancellationToken))
        {
            var usuario = await _usuarioService.ObtenerAsync(datos.UsuarioId, cancellationToken);

            if (usuario is not null)
            {
                datos.NombreCompleto = usuario.NombreCompleto;
            }

            return View(datos);
        }

        var resultado = await _usuarioService.ResetPasswordAsync(datos, cancellationToken);

        if (!resultado.Exito)
        {
            ModelState.AddModelError(
                string.Empty,
                resultado.Mensaje ?? "No se pudo restablecer la contraseña.");
            this.AgregarErrores(resultado.Errores);

            var usuario = await _usuarioService.ObtenerAsync(datos.UsuarioId, cancellationToken);

            if (usuario is not null)
            {
                datos.NombreCompleto = usuario.NombreCompleto;
            }

            return View(datos);
        }

        TempData["Exito"] = resultado.Mensaje;
        return RedirectToAction(nameof(Detalle), new { id = datos.UsuarioId });
    }

    [Authorize(Roles = RolesSistema.Administrador)]
    [RequierePermiso(PermisosSistema.UsuariosEditar)]
    [HttpPost]
    public async Task<IActionResult> Desbloquear(string id, CancellationToken cancellationToken)
    {
        var resultado = await _usuarioService.DesbloquearAsync(id, cancellationToken);

        if (resultado.Exito)
        {
            TempData["Exito"] = resultado.Mensaje;
        }
        else
        {
            TempData["Error"] = resultado.Mensaje;
        }

        return RedirectToAction(nameof(Detalle), new { id });
    }

    private async Task<UsuarioCrearViewModel> CrearModeloAsync(
        UsuarioCrearDto usuario,
        CancellationToken cancellationToken)
    {
        return new UsuarioCrearViewModel
        {
            Usuario = usuario,
            RolesDisponibles = await _usuarioService.ObtenerNombresRolesAsync(cancellationToken)
        };
    }

    private async Task CargarRolesAsync(CancellationToken cancellationToken)
    {
        ViewData["RolesDisponibles"] = await _usuarioService.ObtenerNombresRolesAsync(cancellationToken);
    }
}
