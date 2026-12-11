using AssetManager.Application.Dtos.Catalogos;
using AssetManager.Application.Interfaces;
using AssetManager.Domain.Security;
using AssetManager.Web.Models;
using AssetManager.Web.Security;
using Microsoft.AspNetCore.Mvc;

namespace AssetManager.Web.Controllers;

/// <summary>
/// Catálogos de activos (estados, marcas, líneas, proveedores y departamentos):
/// alta, edición y baja. Los nombres son únicos dentro de cada catálogo y al
/// renombrar uno que ya usan activos, el cambio se les propaga.
/// </summary>
[RequierePermiso(PermisosSistema.ActivosVer)]
public sealed class CatalogosController : Controller
{
    private readonly ICatalogoService _catalogos;

    public CatalogosController(ICatalogoService catalogos)
    {
        _catalogos = catalogos;
    }

    [HttpGet]
    public Task<IActionResult> Estado(int? editar, CancellationToken cancellationToken) =>
        IndiceAsync(TipoCatalogo.Estado, editar, cancellationToken);

    [HttpGet]
    public Task<IActionResult> Marca(int? editar, CancellationToken cancellationToken) =>
        IndiceAsync(TipoCatalogo.Marca, editar, cancellationToken);

    [HttpGet]
    public Task<IActionResult> Linea(int? editar, CancellationToken cancellationToken) =>
        IndiceAsync(TipoCatalogo.Linea, editar, cancellationToken);

    [HttpGet]
    public Task<IActionResult> Proveedor(int? editar, CancellationToken cancellationToken) =>
        IndiceAsync(TipoCatalogo.Proveedor, editar, cancellationToken);

    [HttpGet]
    public Task<IActionResult> Departamento(int? editar, CancellationToken cancellationToken) =>
        IndiceAsync(TipoCatalogo.Departamento, editar, cancellationToken);

    [HttpPost]
    [RequierePermiso(PermisosSistema.ActivosCrear)]
    public async Task<IActionResult> Crear(CatalogoViewModel modelo, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return await VistaAsync(modelo, cancellationToken);
        }

        var resultado = await _catalogos.CrearAsync(
            modelo.Formulario.Tipo,
            modelo.Formulario.Nombre,
            modelo.Formulario.CuentaDepartamento,
            cancellationToken);

        if (!resultado.Exito)
        {
            ModelState.AddModelError(
                string.Empty,
                resultado.Mensaje ?? "No se pudo guardar el elemento del catálogo.");

            return await VistaAsync(modelo, cancellationToken);
        }

        TempData["Info"] = resultado.Mensaje;
        return RedirectToAction(modelo.Formulario.Tipo.ToString());
    }

    [HttpPost]
    [RequierePermiso(PermisosSistema.ActivosEditar)]
    public async Task<IActionResult> Actualizar(CatalogoViewModel modelo, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return await VistaAsync(modelo, cancellationToken);
        }

        var resultado = await _catalogos.ActualizarAsync(
            modelo.Formulario.Tipo,
            modelo.Formulario.Id ?? 0,
            modelo.Formulario.Nombre,
            modelo.Formulario.CuentaDepartamento,
            cancellationToken);

        if (!resultado.Exito)
        {
            ModelState.AddModelError(
                string.Empty,
                resultado.Mensaje ?? "No se pudo actualizar el elemento del catálogo.");

            return await VistaAsync(modelo, cancellationToken);
        }

        TempData["Info"] = resultado.Mensaje;
        return RedirectToAction(modelo.Formulario.Tipo.ToString());
    }

    [HttpPost]
    [RequierePermiso(PermisosSistema.ActivosEditar)]
    public async Task<IActionResult> Eliminar(
        TipoCatalogo tipo,
        int id,
        CancellationToken cancellationToken)
    {
        var resultado = await _catalogos.EliminarAsync(tipo, id, cancellationToken);

        if (resultado.Exito)
        {
            TempData["Info"] = resultado.Mensaje;
        }
        else
        {
            TempData["Error"] = resultado.Mensaje ?? "No se pudo eliminar el elemento del catálogo.";
        }

        return RedirectToAction(tipo.ToString());
    }

    private async Task<IActionResult> IndiceAsync(
        TipoCatalogo tipo,
        int? editar,
        CancellationToken cancellationToken)
    {
        var formulario = new CatalogoFormDto { Tipo = tipo };

        if (editar.HasValue)
        {
            var item = (await _catalogos.ListarAsync(tipo, cancellationToken))
                .FirstOrDefault(x => x.Id == editar.Value);

            if (item is null)
            {
                TempData["Error"] = "El elemento no existe en el catálogo.";
                return RedirectToAction(tipo.ToString());
            }

            formulario = new CatalogoFormDto
            {
                Tipo = tipo,
                Id = item.Id,
                Nombre = item.Nombre,
                CuentaDepartamento = item.CuentaDepartamento
            };
        }

        return View("Indice", await CrearModeloAsync(tipo, formulario, cancellationToken));
    }

    /// <summary>Vuelve a pintar la lista conservando lo capturado en el formulario.</summary>
    private async Task<IActionResult> VistaAsync(
        CatalogoViewModel modelo,
        CancellationToken cancellationToken)
    {
        return View("Indice", await CrearModeloAsync(
            modelo.Formulario.Tipo,
            modelo.Formulario,
            cancellationToken));
    }

    private async Task<CatalogoViewModel> CrearModeloAsync(
        TipoCatalogo tipo,
        CatalogoFormDto formulario,
        CancellationToken cancellationToken)
    {
        return new CatalogoViewModel
        {
            Tipo = tipo,
            Titulo = tipo.Titulo(),
            Items = await _catalogos.ListarAsync(tipo, cancellationToken),
            Formulario = formulario
        };
    }
}
