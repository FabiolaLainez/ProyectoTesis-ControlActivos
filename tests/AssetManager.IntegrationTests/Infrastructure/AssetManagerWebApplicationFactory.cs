using AssetManager.Application.Interfaces;
using AssetManager.Infrastructure.Data;
using AssetManager.Infrastructure.Data.Interceptors;
using AssetManager.IntegrationTests.Fixtures;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace AssetManager.IntegrationTests.Infrastructure;

/// <summary>
/// Levanta la aplicación web real con una base de datos SQLite temporal aislada por prueba.
/// </summary>
public sealed class AssetManagerWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _rutaBaseDatos = Path.Combine(
        Path.GetTempPath(),
        "AssetManagerIntegrationTests",
        $"assetmanager-{Guid.NewGuid():N}.db");

    private readonly string _rutaFotos = Path.Combine(
        Path.GetTempPath(),
        "AssetManagerIntegrationTests",
        $"fotos-{Guid.NewGuid():N}");

    public AssetManagerWebApplicationFactory()
    {
        var directorio = Path.GetDirectoryName(_rutaBaseDatos);

        if (!string.IsNullOrWhiteSpace(directorio))
        {
            Directory.CreateDirectory(directorio);
        }
    }

    /// <summary>Correos enviados durante la prueba (reemplaza al remitente real).</summary>
    public CorreoCapturado Correo { get; } = new();

    /// <summary>
    /// La aplicación ya no siembra datos de ejemplo, así que cada base temporal
    /// de prueba recibe los activos que necesitan los casos antes de usarlos.
    /// </summary>
    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        SembrarActivosDePrueba(host.Services);
        return host;
    }

    private static void SembrarActivosDePrueba(IServiceProvider servicios)
    {
        using var alcance = servicios.CreateScope();
        var dbContext = alcance.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        if (dbContext.Activos.Any())
        {
            return;
        }

        var ahora = DateTime.UtcNow;

        foreach (var activo in ActivosEjemplo.Crear())
        {
            activo.FechaCreacion = ahora;
            activo.FechaModificacion = ahora;
            dbContext.Activos.Add(activo);
        }

        dbContext.SaveChanges();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((_, configuracion) =>
        {
            configuracion.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Seed:ImagenesPath"] = _rutaFotos,
                ["Seguridad:MaxIntentosFallidos"] = "5",
                ["Seguridad:MinutosBloqueo"] = "15",
                ["Seguridad:DesactivacionAutomatica"] = "false",
                ["Notificaciones:GeneracionAutomatica"] = "false"
            });
        });

        builder.ConfigureTestServices(services =>
        {
            // El producto siempre usa SQL Server; las pruebas reemplazan ese registro
            // por SQLite sobre un archivo temporal aislado por prueba. En EF 9+ las
            // acciones de opciones se acumulan en IDbContextOptionsConfiguration, así
            // que hay que quitar también las del producto para no registrar dos
            // proveedores a la vez. Se conserva el interceptor de auditoría, que en el
            // producto viaja dentro de las opciones.
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<ApplicationDbContext>();
            services.AddDbContext<ApplicationDbContext>((proveedor, opciones) =>
            {
                opciones.UseSqlite($"Data Source={_rutaBaseDatos}");
                opciones.AddInterceptors(proveedor.GetRequiredService<AuditoriaInterceptor>());
            });

            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Correo);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            LimpiarBaseDatos();
        }
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        LimpiarBaseDatos();
    }

    private void LimpiarBaseDatos()
    {
        SqliteConnection.ClearAllPools();

        try
        {
            if (File.Exists(_rutaBaseDatos))
            {
                File.Delete(_rutaBaseDatos);
            }
        }
        catch (IOException)
        {
            // El archivo queda en el directorio temporal y se reutiliza la limpieza del sistema.
        }
        catch (UnauthorizedAccessException)
        {
            // Igual que el caso anterior: no debe ocultar el resultado de la prueba.
        }

        try
        {
            if (Directory.Exists(_rutaFotos))
            {
                Directory.Delete(_rutaFotos, recursive: true);
            }
        }
        catch (IOException)
        {
            // Mismo criterio que la base de datos: la limpieza del sistema se encarga.
        }
        catch (UnauthorizedAccessException)
        {
            // Igual que el caso anterior.
        }
    }
}
