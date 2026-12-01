using AssetManager.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AssetManager.Infrastructure.Services;

/// <summary>
/// Revisa diariamente las cuentas inactivas y las desactiva. La primera revisión se hace
/// poco después de iniciar la aplicación.
/// </summary>
public sealed class InactividadHostedService : BackgroundService
{
    private static readonly TimeSpan EsperaInicial = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan Intervalo = TimeSpan.FromHours(24);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<InactividadHostedService> _logger;

    public InactividadHostedService(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<InactividadHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_configuration.GetValue("Seguridad:DesactivacionAutomatica", true))
        {
            _logger.LogInformation("La desactivación automática por inactividad está deshabilitada.");
            return;
        }

        try
        {
            await Task.Delay(EsperaInicial, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var alcance = _scopeFactory.CreateAsyncScope();
                var servicio = alcance.ServiceProvider.GetRequiredService<IUsuarioInactividadService>();
                var desactivados = await servicio.DesactivarInactivosAsync(stoppingToken);

                if (desactivados > 0)
                {
                    _logger.LogInformation(
                        "Se desactivaron {Cantidad} cuentas por inactividad.",
                        desactivados);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ocurrió un error al revisar las cuentas inactivas.");
            }

            try
            {
                await Task.Delay(Intervalo, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }
}
