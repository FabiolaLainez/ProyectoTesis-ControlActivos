using System.Net;
using AssetManager.Domain.Entities;
using AssetManager.Domain.Security;
using AssetManager.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssetManager.IntegrationTests;

public sealed class UsuariosIntegrationTests : IntegrationTestBase
{
    [Fact]
    public async Task Crear_usuario_sin_password_y_con_un_solo_rol()
    {
        await IniciarSesionComoAdministradorAsync();

        var respuesta = await PostFormAsync(
            "/Usuarios/Crear",
            new Dictionary<string, string?>
            {
                ["Usuario.NombreCompleto"] = "Nuevo Usuario",
                ["Usuario.Email"] = "nuevo@hospitalbendana.com",
                ["Usuario.Activo"] = "true",
                ["Usuario.Rol"] = RolesSistema.Consulta
            },
            "/Usuarios/Crear");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);

        var usuario = await ObtenerUsuarioAsync("nuevo@hospitalbendana.com");

        using var alcance = Factory.Services.CreateScope();
        var userManager = alcance.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        Assert.False(await userManager.HasPasswordAsync(usuario));
        Assert.True(usuario.DebeCambiarPassword);

        var roles = await userManager.GetRolesAsync(usuario);
        Assert.Single(roles);
        Assert.Equal(RolesSistema.Consulta, roles[0]);
    }

    [Fact]
    public async Task Crear_usuario_con_dominio_no_permitido_es_rechazado()
    {
        await IniciarSesionComoAdministradorAsync();

        var respuesta = await PostFormAsync(
            "/Usuarios/Crear",
            new Dictionary<string, string?>
            {
                ["Usuario.NombreCompleto"] = "Usuario Fuera de Dominio",
                ["Usuario.Email"] = "fuera.dominio@yahoo.com",
                ["Usuario.Activo"] = "true",
                ["Usuario.Rol"] = RolesSistema.Consulta
            },
            "/Usuarios/Crear");

        var html = await respuesta.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("Dominios aceptados", html, StringComparison.OrdinalIgnoreCase);

        var usuarioNoCreado = await ConsultarDbAsync(async dbContext =>
            await dbContext.Users
                .AsNoTracking()
                .AnyAsync(u => u.Email == "fuera.dominio@yahoo.com"));

        Assert.False(usuarioNoCreado);
    }

    [Fact]
    public async Task Primer_acceso_permite_crear_la_contrasena()
    {
        await CrearUsuarioSinPasswordAsync("primer.acceso@hospitalbendana.com", RolesSistema.Consulta);

        var respuesta = await PostFormAsync(
            "/Account/PrimerAcceso",
            new Dictionary<string, string?>
            {
                ["Email"] = "primer.acceso@hospitalbendana.com",
                ["Password"] = "Nueva123!",
                ["ConfirmarPassword"] = "Nueva123!"
            },
            "/Account/PrimerAcceso");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        Assert.Contains(
            "/Account/Login",
            respuesta.Headers.Location?.OriginalString ?? string.Empty,
            StringComparison.OrdinalIgnoreCase);

        var usuario = await ObtenerUsuarioAsync("primer.acceso@hospitalbendana.com");

        using (var alcance = Factory.Services.CreateScope())
        {
            var userManager = alcance.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            Assert.True(await userManager.HasPasswordAsync(usuario));
        }

        Assert.False(usuario.DebeCambiarPassword);

        var login = await IniciarSesionAsync("primer.acceso@hospitalbendana.com", "Nueva123!");
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
    }

    [Fact]
    public async Task Editar_usuario_permite_cambiar_el_rol()
    {
        await IniciarSesionComoAdministradorAsync();

        var usuario = await CrearUsuarioAsync(
            "cambia.rol@hospitalbendana.com",
            "Clave123!",
            debeCambiarPassword: false,
            RolesSistema.Consulta);

        var respuesta = await PostFormAsync(
            "/Usuarios/Editar",
            new Dictionary<string, string?>
            {
                ["Id"] = usuario.Id,
                ["NombreCompleto"] = usuario.NombreCompleto,
                ["Email"] = usuario.Email,
                ["Rol"] = RolesSistema.Administrador,
                ["Activo"] = "true"
            },
            $"/Usuarios/Editar/{usuario.Id}");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);

        using var alcance = Factory.Services.CreateScope();
        var userManager = alcance.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var actualizado = await userManager.FindByIdAsync(usuario.Id);

        Assert.NotNull(actualizado);

        var roles = await userManager.GetRolesAsync(actualizado);
        Assert.Single(roles);
        Assert.Equal(RolesSistema.Administrador, roles[0]);
    }

    [Fact]
    public async Task Usuario_no_administrador_no_puede_crear_usuarios()
    {
        var rol = await CrearRolAsync("GestorUsuarios");

        await ConsultarDbAsync(async dbContext =>
        {
            var permiso = await dbContext.Permisos
                .SingleAsync(p => p.Clave == PermisosSistema.UsuariosCrear);

            dbContext.RolesPermisos.Add(new RolPermiso
            {
                RolId = rol.Id,
                PermisoId = permiso.Id
            });

            await dbContext.SaveChangesAsync();
            return true;
        });

        var usuario = await CrearUsuarioAsync(
            "gestor@hospitalbendana.com",
            "Clave123!",
            debeCambiarPassword: false,
            "GestorUsuarios");

        await IniciarSesionAsync(usuario.Email!, "Clave123!");

        var respuesta = await Client.GetAsync("/Usuarios/Crear");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        Assert.Contains(
            "/Account/AccesoDenegado",
            respuesta.Headers.Location?.OriginalString ?? string.Empty,
            StringComparison.OrdinalIgnoreCase);
    }

    private async Task<ApplicationUser> CrearUsuarioSinPasswordAsync(string email, string rol)
    {
        using var alcance = Factory.Services.CreateScope();
        var userManager = alcance.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var usuario = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            NombreCompleto = $"Usuario {email.Split('@')[0]}",
            Activo = true,
            FechaCreacion = DateTime.UtcNow,
            DebeCambiarPassword = true,
            LockoutEnabled = true
        };

        var creacion = await userManager.CreateAsync(usuario);
        Assert.True(creacion.Succeeded, string.Join("; ", creacion.Errors.Select(e => e.Description)));

        var asignacion = await userManager.AddToRoleAsync(usuario, rol);
        Assert.True(asignacion.Succeeded, string.Join("; ", asignacion.Errors.Select(e => e.Description)));

        return usuario;
    }

    private async Task<ApplicationUser> IniciarSesionComoAdministradorAsync()
    {
        var email = "admin.usuarios@hospitalbendana.com";
        var usuario = await CrearUsuarioAsync(
            email,
            "Clave123!",
            debeCambiarPassword: false,
            RolesSistema.Administrador);

        await IniciarSesionAsync(email, "Clave123!");
        return usuario;
    }
}
