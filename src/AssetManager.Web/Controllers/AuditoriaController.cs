using AssetManager.Application.Dtos.Auditoria;
using AssetManager.Application.Interfaces;
using AssetManager.Domain.Security;
using AssetManager.Web.Models;
using AssetManager.Web.Security;
using Microsoft.AspNetCore.Mvc;

namespace AssetManager.Web.Controllers;

[RequierePermiso(PermisosSistema.AuditoriaVer)]
public sealed class AuditoriaController : Controller
{
    private static readonly HashSet<int> TamanosPaginaPermitidos = [20, 50, 100];

    private readonly IAuditoriaService _auditoriaService;

    public AuditoriaController(IAuditoriaService auditoriaService)
    {
        _auditoriaService = auditoriaService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(AuditoriaFiltro filtro, CancellationToken cancellationToken)
    {
        if (!TamanosPaginaPermitidos.Contains(filtro.PageSize))
        {
            filtro.PageSize = 20;
        }

        filtro.Page = Math.Max(filtro.Page, 1);

        var resultado = await _auditoriaService.BuscarAsync(filtro, cancellationToken);
        var opciones = await _auditoriaService.ObtenerOpcionesAsync(cancellationToken);

        return View(new AuditoriaIndexViewModel
        {
            Resultado = resultado,
            Filtro = filtro,
            Opciones = opciones
        });
    }
}
