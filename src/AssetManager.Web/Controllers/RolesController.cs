using AssetManager.Application.Dtos.Roles;
using AssetManager.Application.Interfaces;
using AssetManager.Domain.Security;
using AssetManager.Web.Extensions;
using AssetManager.Web.Models;
using AssetManager.Web.Security;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace AssetManager.Web.Controllers;

[RequierePermiso(PermisosSistema.RolesVer)]
public sealed class RolesController : Controller
{
    private static readonly HashSet<int> TamanosPaginaPermitidos = [10, 20, 50];

    private readonly IRolService _rolService;
    private readonly IValidator<RolEditarDto> _rolValidator;

    public RolesController(IRolService rolService, IValidator<RolEditarDto> rolValidator)
    {
        _rolService = rolService;
        _rolValidator = rolValidator;
    }

    [HttpGet]
    public async Task<IActionResult> Index(RolFiltro filtro, CancellationToken cancellationToken)
    {
        if (!TamanosPaginaPermitidos.Contains(filtro.PageSize))
        {
            filtro.PageSize = 10;
        }

        filtro.Page = Math.Max(filtro.Page, 1);

        var resultado = await _rolService.ListarAsync(filtro, cancellationToken);

        return View(new RolesIndexViewModel
        {
            Resultado = resultado,
            Filtro = filtro
        });
    }

    [HttpGet]
    public async Task<IActionResult> Detalle(string id, CancellationToken cancellationToken)
    {
        var rol = await _rolService.ObtenerAsync(id, cancellationToken);

        if (rol is null)
        {
            TempData["Error"] = "El rol solicitado no existe.";
            return RedirectToAction(nameof(Index));
        }

        return View(rol);
    }

    [RequierePermiso(PermisosSistema.RolesCrear)]
    [HttpGet]
    public async Task<IActionResult> Crear(CancellationToken cancellationToken)
    {
        return View(await CrearModeloAsync(new RolEditarDto(), cancellationToken));
    }

    [RequierePermiso(PermisosSistema.RolesCrear)]
    [HttpPost]
    public async Task<IActionResult> Crear(RolEditarDto rol, CancellationToken cancellationToken)
    {
        if (!await this.ValidarAsync(_rolValidator, rol, cancellationToken))
        {
            return View(await CrearModeloAsync(rol, cancellationToken));
        }

        var resultado = await _rolService.CrearAsync(rol, cancellationToken);

        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Mensaje ?? "No se pudo crear el rol.");
            this.AgregarErrores(resultado.Errores);

            return View(await CrearModeloAsync(rol, cancellationToken));
        }

        TempData["Exito"] = resultado.Mensaje;
        return RedirectToAction(nameof(Index));
    }

    [RequierePermiso(PermisosSistema.RolesEditar)]
    [HttpGet]
    public async Task<IActionResult> Editar(string id, CancellationToken cancellationToken)
    {
        var rol = await _rolService.ObtenerParaEditarAsync(id, cancellationToken);

        if (rol is null)
        {
            TempData["Error"] = "El rol solicitado no existe.";
            return RedirectToAction(nameof(Index));
        }

        return View(await CrearModeloAsync(rol, cancellationToken));
    }

    [RequierePermiso(PermisosSistema.RolesEditar)]
    [HttpPost]
    public async Task<IActionResult> Editar(
        string id,
        RolEditarDto rol,
        CancellationToken cancellationToken)
    {
        rol.Id = id;

        if (!await this.ValidarAsync(_rolValidator, rol, cancellationToken))
        {
            return View(await CrearModeloAsync(rol, cancellationToken));
        }

        var resultado = await _rolService.ActualizarAsync(rol, cancellationToken);

        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Mensaje ?? "No se pudo actualizar el rol.");
            this.AgregarErrores(resultado.Errores);

            return View(await CrearModeloAsync(rol, cancellationToken));
        }

        TempData["Exito"] = resultado.Mensaje;
        return RedirectToAction(nameof(Detalle), new { id });
    }

    private async Task<RolFormViewModel> CrearModeloAsync(
        RolEditarDto rol,
        CancellationToken cancellationToken)
    {
        return new RolFormViewModel
        {
            Rol = rol,
            Matriz = await _rolService.ObtenerMatrizPermisosAsync(cancellationToken)
        };
    }
}
