using System.Security.Claims;
using AssetManager.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace AssetManager.Web.Security;

/// <summary>
/// Agrega al cookie de autenticación el nombre completo y la marca de cambio obligatorio de contraseña.
/// </summary>
public sealed class ApplicationUserClaimsPrincipalFactory
    : UserClaimsPrincipalFactory<ApplicationUser, Rol>
{
    public ApplicationUserClaimsPrincipalFactory(
        UserManager<ApplicationUser> userManager,
        RoleManager<Rol> roleManager,
        IOptions<IdentityOptions> optionsAccessor)
        : base(userManager, roleManager, optionsAccessor)
    {
    }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);

        identity.AddClaim(new Claim(ClaimsApp.NombreCompleto, user.NombreCompleto));
        identity.AddClaim(new Claim(
            ClaimsApp.DebeCambiarPassword,
            user.DebeCambiarPassword ? "true" : "false"));

        // Correo del usuario: se usa para registrar quién autoriza una baja.
        if (!string.IsNullOrWhiteSpace(user.Email)
            && !identity.HasClaim(ClaimTypes.Email, user.Email))
        {
            identity.AddClaim(new Claim(ClaimTypes.Email, user.Email));
        }

        return identity;
    }
}
