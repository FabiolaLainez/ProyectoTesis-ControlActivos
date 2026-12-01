using System.Diagnostics;
using AssetManager.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetManager.Web.Controllers;

[Authorize]
public sealed class HomeController : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error(int? statusCode = null)
    {
        var modelo = new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier,
            StatusCode = statusCode
        };

        modelo.Mensaje = statusCode switch
        {
            401 => "Debe iniciar sesión para acceder a esta página.",
            403 => "No tiene permisos para acceder a esta página.",
            404 => "La página o el recurso solicitado no existe.",
            500 => "Ocurrió un error interno al procesar la solicitud.",
            _ => "No fue posible completar la solicitud."
        };

        return View(modelo);
    }
}
