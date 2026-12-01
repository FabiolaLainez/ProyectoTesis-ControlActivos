using AssetManager.Application.Dtos.Configuracion;
using AssetManager.Application.Interfaces;
using AssetManager.Domain.Security;
using AssetManager.Web.Extensions;
using AssetManager.Web.Security;
using AssetManager.Web.Services;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace AssetManager.Web.Controllers;

[RequierePermiso(PermisosSistema.ConfiguracionVer)]
public sealed class ConfiguracionController : Controller
{
    private readonly IConfiguracionService _configuracionService;
    private readonly ArchivoImagenService _archivos;
    private readonly IValidator<ConfiguracionGeneralDto> _configuracionValidator;

    public ConfiguracionController(
        IConfiguracionService configuracionService,
        ArchivoImagenService archivos,
        IValidator<ConfiguracionGeneralDto> configuracionValidator)
    {
        _configuracionService = configuracionService;
        _archivos = archivos;
        _configuracionValidator = configuracionValidator;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        return View(await _configuracionService.ObtenerAsync(cancellationToken));
    }

    [RequierePermiso(PermisosSistema.ConfiguracionEditar)]
    [HttpPost]
    [RequestSizeLimit(ArchivoImagenService.TamanoMaximoBytes * 2)]
    public async Task<IActionResult> Index(
        ConfiguracionGeneralDto configuracion,
        IFormFile? logo,
        bool quitarLogo,
        CancellationToken cancellationToken)
    {
        if (!await this.ValidarAsync(_configuracionValidator, configuracion, cancellationToken))
        {
            return View(configuracion);
        }

        var logoAnterior = (await _configuracionService.ObtenerAsync(cancellationToken)).LogoPath;
        string? logoNuevo = null;

        if (logo is not null && logo.Length > 0)
        {
            var (resultadoLogo, ruta) = await _archivos.GuardarLogoAsync(logo, cancellationToken);

            if (!resultadoLogo.Exito)
            {
                ModelState.AddModelError("logo", resultadoLogo.Mensaje ?? "No se pudo guardar el logo.");
                return View(configuracion);
            }

            logoNuevo = ruta;
            configuracion.LogoPath = ruta;
        }
        else if (quitarLogo)
        {
            configuracion.LogoPath = null;
        }

        var resultado = await _configuracionService.GuardarAsync(configuracion, cancellationToken);

        if (!resultado.Exito)
        {
            _archivos.EliminarLogo(logoNuevo);
            ModelState.AddModelError(
                string.Empty,
                resultado.Mensaje ?? "No se pudo guardar la configuración.");
            this.AgregarErrores(resultado.Errores);

            return View(configuracion);
        }

        if (!string.Equals(logoAnterior, configuracion.LogoPath, StringComparison.OrdinalIgnoreCase))
        {
            _archivos.EliminarLogo(logoAnterior);
        }

        var mensaje = resultado.Mensaje ?? "La configuración general se guardó correctamente.";

        if (logoNuevo is not null)
        {
            mensaje += " Logo actualizado.";
        }
        else if (quitarLogo)
        {
            mensaje += " Logo eliminado.";
        }

        TempData["Exito"] = mensaje;
        return RedirectToAction(nameof(Index));
    }
}
