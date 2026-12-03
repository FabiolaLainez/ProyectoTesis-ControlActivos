using AssetManager.Domain.Entities;
using AssetManager.Infrastructure.Data;
using AssetManager.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace AssetManager.UnitTests;

public sealed class PermisoCacheTests
{
    [Fact]
    public async Task La_cache_se_invalida_al_cambiar_los_permisos_de_un_rol()
    {
        await using var conexion = new SqliteConnection("Data Source=:memory:");
        await conexion.OpenAsync();

        var opciones = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(conexion)
            .Options;

        await using var contexto = new ApplicationDbContext(opciones);
        await contexto.Database.EnsureCreatedAsync();

        var permisoVer = new Permiso
        {
            Clave = "Usuarios.Ver",
            Modulo = "Usuarios",
            Accion = "Ver",
            Descripcion = "Consultar usuarios"
        };

        var permisoCrear = new Permiso
        {
            Clave = "Usuarios.Crear",
            Modulo = "Usuarios",
            Accion = "Crear",
            Descripcion = "Crear usuarios"
        };

        contexto.Permisos.AddRange(permisoVer, permisoCrear);
        contexto.Roles.Add(new Rol("Operador")
        {
            Id = "rol-operador",
            NormalizedName = "OPERADOR"
        });

        contexto.Users.Add(new ApplicationUser
        {
            Id = "usuario-1",
            UserName = "operador@hospitalbendana.com",
            NormalizedUserName = "OPERADOR@EMPRESA.LOCAL",
            Email = "operador@hospitalbendana.com",
            NormalizedEmail = "OPERADOR@EMPRESA.LOCAL",
            EmailConfirmed = true,
            NombreCompleto = "Operador de Prueba",
            FechaCreacion = DateTime.UtcNow,
            LockoutEnabled = true
        });

        await contexto.SaveChangesAsync();

        contexto.RolesPermisos.Add(new RolPermiso
        {
            RolId = "rol-operador",
            PermisoId = permisoVer.Id
        });

        contexto.UserRoles.Add(new IdentityUserRole<string>
        {
            UserId = "usuario-1",
            RoleId = "rol-operador"
        });

        await contexto.SaveChangesAsync();

        using var cache = new MemoryCache(new MemoryCacheOptions());
        var version = new PermisoCacheVersion();
        var servicio = new PermisoService(contexto, cache, version);

        var permisosIniciales = await servicio.ObtenerPermisosAsync("usuario-1");
        Assert.Single(permisosIniciales);
        Assert.Contains("Usuarios.Ver", permisosIniciales);

        contexto.RolesPermisos.Add(new RolPermiso
        {
            RolId = "rol-operador",
            PermisoId = permisoCrear.Id
        });

        await contexto.SaveChangesAsync();

        var permisosCacheados = await servicio.ObtenerPermisosAsync("usuario-1");
        Assert.Single(permisosCacheados);

        servicio.InvalidarTodos();

        var permisosActualizados = await servicio.ObtenerPermisosAsync("usuario-1");
        Assert.Equal(2, permisosActualizados.Count);
        Assert.True(await servicio.TienePermisoAsync("usuario-1", "Usuarios.Crear"));
    }
}
