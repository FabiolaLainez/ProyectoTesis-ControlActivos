using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Activos;
using AssetManager.Application.Handlers.Activos;
using AssetManager.Application.Interfaces;
using AssetManager.Infrastructure.Configuration;
using AssetManager.Infrastructure.Data;
using AssetManager.Infrastructure.Data.Interceptors;
using AssetManager.Infrastructure.Handlers;
using AssetManager.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AssetManager.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // SQL Server es el único proveedor del producto. Las pruebas de integración
        // reemplazan este registro con su propio proveedor (SQLite) en ConfigureTestServices.
        services.AddDbContext<ApplicationDbContext>((proveedor, options) =>
        {
            var configuracion = proveedor.GetRequiredService<IConfiguration>();

            var connectionString = configuracion.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Falta la cadena de conexión 'DefaultConnection' en la configuración.");

            options.UseSqlServer(connectionString, sqlServer =>
            {
                sqlServer.EnableRetryOnFailure(3);
            });

            options.AddInterceptors(proveedor.GetRequiredService<AuditoriaInterceptor>());
        });

        services.AddHttpContextAccessor();
        services.AddMemoryCache();

        services.AddScoped<AuditoriaInterceptor>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<IPermisoService, PermisoService>();
        services.AddScoped<IConfiguracionService, ConfiguracionService>();
        services.AddScoped<IAuditoriaService, AuditoriaService>();
        services.AddScoped<IUsuarioService, UsuarioService>();
        services.AddScoped<IRolService, RolService>();
        services.AddScoped<IActivoService, ActivoService>();
        services.AddScoped<IDepreciacionService, DepreciacionService>();
        services.AddScoped<INotificacionService, NotificacionService>();
        services.AddScoped<ICatalogoService, CatalogoService>();
        services.AddScoped<IQueryHandler<DetalleActivoQuery, DetalleActivoDto?>, DetalleActivoHandler>();
        services.AddSingleton<IDirectorioService, DirectorioService>();
        services.AddSingleton<PermisoCacheVersion>();

        services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.Seccion));
        services.AddScoped<IEmailSender, EmailSender>();
        services.AddScoped<IUsuarioInactividadService, UsuarioInactividadService>();
        services.AddHostedService<InactividadHostedService>();
        services.AddHostedService<NotificacionHostedService>();

        return services;
    }
}
