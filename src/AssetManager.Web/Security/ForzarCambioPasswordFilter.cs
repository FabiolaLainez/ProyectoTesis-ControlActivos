using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AssetManager.Web.Security;

/// <summary>
/// Redirige a /Account/CambiarPassword mientras el usuario tenga pendiente el cambio obligatorio.
/// Permite únicamente las acciones necesarias para completar el cambio o cerrar sesión.
/// </summary>
public sealed class ForzarCambioPasswordFilter : IAsyncActionFilter
{
    private static readonly HashSet<string> AccionesPermitidas =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "CambiarPassword",
            "Logout"
        };

    public async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        var usuario = context.HttpContext.User;

        if (usuario.Identity?.IsAuthenticated == true
            && string.Equals(
                usuario.FindFirstValue(ClaimsApp.DebeCambiarPassword),
                "true",
                StringComparison.OrdinalIgnoreCase))
        {
            var controlador = context.RouteData.Values["controller"]?.ToString();
            var accion = context.RouteData.Values["action"]?.ToString();

            var esAccionPermitida = string.Equals(
                    controlador,
                    "Account",
                    StringComparison.OrdinalIgnoreCase)
                && accion is not null
                && AccionesPermitidas.Contains(accion);

            if (!esAccionPermitida)
            {
                var returnUrl = context.HttpContext.Request.Path
                    + context.HttpContext.Request.QueryString;

                context.Result = new RedirectToActionResult(
                    "CambiarPassword",
                    "Account",
                    new { returnUrl = returnUrl.ToString() });
                return;
            }
        }

        await next();
    }
}
