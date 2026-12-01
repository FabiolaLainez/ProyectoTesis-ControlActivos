using System.Security.Claims;
using AssetManager.Application.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AssetManager.Web.Security;

/// <summary>
/// Exige autenticación y que alguno de los roles del usuario incluya el permiso indicado
/// (formato "Modulo.Accion", por ejemplo "Usuarios.Ver").
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequierePermisoAttribute : Attribute, IAsyncAuthorizationFilter
{
    public RequierePermisoAttribute(string clave)
    {
        Clave = clave;
    }

    public string Clave { get; }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var usuario = context.HttpContext.User;

        if (usuario.Identity?.IsAuthenticated != true)
        {
            context.Result = new ChallengeResult();
            return;
        }

        var usuarioId = usuario.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(usuarioId))
        {
            context.Result = new ChallengeResult();
            return;
        }

        var permisoService = context.HttpContext.RequestServices.GetRequiredService<IPermisoService>();
        var autorizado = await permisoService.TienePermisoAsync(
            usuarioId,
            Clave,
            context.HttpContext.RequestAborted);

        if (!autorizado)
        {
            context.Result = new ForbidResult();
        }
    }
}
