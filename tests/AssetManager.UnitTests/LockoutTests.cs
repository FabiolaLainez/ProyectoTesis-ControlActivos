using AssetManager.Domain.Entities;
using AssetManager.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssetManager.UnitTests;

public sealed class LockoutTests
{
    [Fact]
    public async Task La_cuenta_se_bloquea_al_alcanzar_el_maximo_de_intentos_fallidos()
    {
        await using var conexion = new SqliteConnection("Data Source=:memory:");
        await conexion.OpenAsync();

        var servicios = new ServiceCollection();
        servicios.AddLogging();
        servicios.AddDbContext<ApplicationDbContext>(opciones => opciones.UseSqlite(conexion));
        servicios
            .AddIdentity<ApplicationUser, Rol>(opciones =>
            {
                opciones.Password.RequiredLength = 8;
                opciones.Password.RequireUppercase = true;
                opciones.Password.RequireLowercase = true;
                opciones.Password.RequireDigit = true;
                opciones.Password.RequireNonAlphanumeric = true;
                opciones.Lockout.AllowedForNewUsers = true;
                opciones.Lockout.MaxFailedAccessAttempts = 5;
                opciones.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddEntityFrameworkStores<ApplicationDbContext>();

        await using var proveedor = servicios.BuildServiceProvider();
        using var alcance = proveedor.CreateScope();

        var contexto = alcance.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await contexto.Database.EnsureCreatedAsync();

        var userManager = alcance.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var usuario = new ApplicationUser
        {
            UserName = "bloqueo@hospitalbendana.com",
            Email = "bloqueo@hospitalbendana.com",
            EmailConfirmed = true,
            NombreCompleto = "Usuario Bloqueo",
            Activo = true,
            FechaCreacion = DateTime.UtcNow,
            LockoutEnabled = true
        };

        var creacion = await userManager.CreateAsync(usuario, "Password1!");
        Assert.True(creacion.Succeeded);

        for (var intento = 0; intento < 5; intento++)
        {
            await userManager.AccessFailedAsync(usuario);
        }

        Assert.True(await userManager.IsLockedOutAsync(usuario));
        Assert.True(await userManager.GetLockoutEndDateAsync(usuario) > DateTimeOffset.UtcNow);

        // Identity reinicia el contador al aplicar el bloqueo; conservar el bloqueo es lo relevante.
        Assert.Equal(0, await userManager.GetAccessFailedCountAsync(usuario));
    }
}
