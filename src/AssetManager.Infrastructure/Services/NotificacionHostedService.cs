using AssetManager.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AssetManager.Infrastructure.Services;

/// <summary>
/// Revisa diariamente los activos y genera las alertas de fin de vida útil
/// (30 días antes de la fecha de fin), enviando el correo a los destinatarios
/// configurados. La primera revisión se hace poco después de iniciar.
/// </summary>
public sealed class NotificacionHostedService : BackgroundService
{
    private static readonly TimeSpan EsperaInicial = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan Intervalo = TimeSpan.FromHours(24);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<NotificacionHostedService> _logger;

    public NotificacionHostedService(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<NotificacionHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_configuration.GetValue("Notificaciones:GeneracionAutomatica", true))
        {
            _logger.LogInformation("La generación automática de notificaciones está deshabilitada.");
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
                var servicio = alcance.ServiceProvider.GetRequiredService<INotificacionService>();
                var generadas = await servicio.GenerarAlertasVidaUtilAsync(stoppingToken);

                if (generadas > 0)
                {
                    _logger.LogInformation(
                        "Se generaron {Cantidad} notificaciones de fin de vida útil.",
                        generadas);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ocurrió un error al generar las notificaciones de baja.");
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
