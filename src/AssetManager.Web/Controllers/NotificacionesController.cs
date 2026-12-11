using System.Security.Claims;
using AssetManager.Application.Dtos.Notificacion;
using AssetManager.Application.Interfaces;
using AssetManager.Domain.Security;
using AssetManager.Web.Extensions;
using AssetManager.Web.Models;
using AssetManager.Web.Security;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace AssetManager.Web.Controllers;

[RequierePermiso(PermisosSistema.NotificacionesVer)]
public sealed class NotificacionesController : Controller
{
    private static readonly HashSet<int> TamanosPaginaPermitidos = [20, 50, 100];

    private readonly INotificacionService _notificacionService;
    private readonly IConfiguracionService _configuracion;
    private readonly IValidator<NotificacionConfiguracionDto> _configuracionValidator;

    public NotificacionesController(
        INotificacionService notificacionService,
        IConfiguracionService configuracion,
        IValidator<NotificacionConfiguracionDto> configuracionValidator)
    {
        _notificacionService = notificacionService;
        _configuracion = configuracion;
        _configuracionValidator = configuracionValidator;
    }

    [HttpGet]
    public async Task<IActionResult> Index(NotificacionFiltro filtro, CancellationToken cancellationToken)
    {
        if (!TamanosPaginaPermitidos.Contains(filtro.PageSize))
        {
            filtro.PageSize = 20;
        }

        filtro.Page = Math.Max(filtro.Page, 1);

        var resultado = await _notificacionService.BuscarAsync(filtro, cancellationToken);
        var opciones = await _notificacionService.ObtenerOpcionesAsync(cancellationToken);

        return View(new NotificacionesIndexViewModel
        {
            Resultado = resultado,
            Filtro = filtro,
            Opciones = opciones
        });
    }

    [HttpGet]
    public async Task<IActionResult> Detalle(int id, CancellationToken cancellationToken)
    {
        var notificacion = await _notificacionService.ObtenerAsync(id, cancellationToken);

        if (notificacion is null)
        {
            return NotFound();
        }

        return View(notificacion);
    }

    [RequierePermiso(PermisosSistema.NotificacionesEditar)]
    [HttpPost]
    public async Task<IActionResult> Reenviar(int id, CancellationToken cancellationToken)
    {
        var resultado = await _notificacionService.ReenviarAsync(id, cancellationToken);

        TempData[resultado.Exito ? "Exito" : "Error"] = resultado.Mensaje;

        return RedirectToAction(nameof(Detalle), new { id });
    }

    [RequierePermiso(PermisosSistema.NotificacionesAutorizar)]
    [HttpPost]
    public async Task<IActionResult> Autorizar(int id, CancellationToken cancellationToken)
    {
        var resultado = await _notificacionService.AutorizarAsync(
            id,
            ObtenerAprobador(),
            ObtenerRoles(),
            cancellationToken);

        TempData[resultado.Exito ? "Exito" : "Error"] = resultado.Mensaje;

        return RedirectToAction(nameof(Detalle), new { id });
    }

    [RequierePermiso(PermisosSistema.NotificacionesAutorizar)]
    [HttpPost]
    public async Task<IActionResult> Rechazar(int id, string motivo, CancellationToken cancellationToken)
    {
        var resultado = await _notificacionService.RechazarAsync(
            id,
            ObtenerAprobador(),
            ObtenerRoles(),
            motivo ?? string.Empty,
            cancellationToken);

        TempData[resultado.Exito ? "Exito" : "Error"] = resultado.Mensaje;

        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Configuracion(CancellationToken cancellationToken)
    {
        var modelo = await _configuracion.ObtenerNotificacionesAsync(cancellationToken);

        return View(modelo);
    }

    [RequierePermiso(PermisosSistema.NotificacionesEditar)]
    [HttpPost]
    public async Task<IActionResult> Configuracion(
        NotificacionConfiguracionDto modelo,
        CancellationToken cancellationToken)
    {
        if (!await this.ValidarAsync(_configuracionValidator, modelo, cancellationToken))
        {
            return View(modelo);
        }

        var resultado = await _configuracion.GuardarNotificacionesAsync(modelo, cancellationToken);

        TempData[resultado.Exito ? "Exito" : "Error"] = resultado.Mensaje;

        return resultado.Exito
            ? RedirectToAction(nameof(Configuracion))
            : View(modelo);
    }

    /// <summary>Identidad del aprobador para el registro (nombre y correo, si existe).</summary>
    private string ObtenerAprobador()
    {
        var nombre = User.FindFirstValue(ClaimsApp.NombreCompleto)
            ?? User.Identity?.Name
            ?? "Usuario";
        var email = User.FindFirstValue(ClaimTypes.Email);

        return string.IsNullOrWhiteSpace(email) ? nombre : $"{nombre} ({email})";
    }

    private IReadOnlyCollection<string> ObtenerRoles() =>
        User.FindAll(ClaimTypes.Role)
            .Select(claim => claim.Value)
            .ToList();
}
