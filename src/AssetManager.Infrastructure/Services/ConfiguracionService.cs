using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Configuracion;
using AssetManager.Application.Dtos.Notificacion;
using AssetManager.Application.Interfaces;
using AssetManager.Domain.Entities;
using AssetManager.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace AssetManager.Infrastructure.Services;

public sealed class ConfiguracionService : IConfiguracionService
{
    private const string ClaveCache = "configuracion:general";
    private static readonly TimeSpan DuracionCache = TimeSpan.FromHours(8);

    private readonly ApplicationDbContext _dbContext;
    private readonly IMemoryCache _cache;
    private readonly IDirectorioService _directorioService;
    private readonly ICurrentUserService _currentUser;

    public ConfiguracionService(
        ApplicationDbContext dbContext,
        IMemoryCache cache,
        IDirectorioService directorioService,
        ICurrentUserService currentUser)
    {
        _dbContext = dbContext;
        _cache = cache;
        _directorioService = directorioService;
        _currentUser = currentUser;
    }

    public async Task<ConfiguracionGeneralDto> ObtenerAsync(CancellationToken cancellationToken = default)
    {
        var dto = await _cache.GetOrCreateAsync(ClaveCache, async entrada =>
        {
            entrada.AbsoluteExpirationRelativeToNow = DuracionCache;

            var configuracion = await _dbContext.ConfiguracionesGenerales
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == ConfiguracionGeneral.IdUnico, cancellationToken);

            return Mapear(configuracion);
        });

        return Clonar(dto ?? CrearPredeterminada());
    }

    public async Task<ResultadoOperacion> GuardarAsync(
        ConfiguracionGeneralDto dto,
        CancellationToken cancellationToken = default)
    {
        if (!_directorioService.ExisteOCreable(dto.ImagenesPath))
        {
            return ResultadoOperacion.Error(
                "La ruta de imágenes no existe y no se pudo crear. Verifique la ruta y los permisos del servidor.");
        }

        var configuracion = await _dbContext.ConfiguracionesGenerales
            .FirstOrDefaultAsync(c => c.Id == ConfiguracionGeneral.IdUnico, cancellationToken);

        if (configuracion is null)
        {
            configuracion = new ConfiguracionGeneral { Id = ConfiguracionGeneral.IdUnico };
            _dbContext.ConfiguracionesGenerales.Add(configuracion);
        }

        configuracion.NombreEmpresa = dto.NombreEmpresa.Trim();
        configuracion.Telefono = Normalizar(dto.Telefono);
        configuracion.Direccion = Normalizar(dto.Direccion);
        configuracion.EmailContacto = Normalizar(dto.EmailContacto);
        configuracion.ImagenesPath = dto.ImagenesPath.Trim();
        configuracion.LogoPath = Normalizar(dto.LogoPath);
        configuracion.FechaModificacion = DateTime.UtcNow;
        configuracion.ModificadoPor = _currentUser.Nombre ?? "Sistema";

        await _dbContext.SaveChangesAsync(cancellationToken);
        InvalidarCache();

        return ResultadoOperacion.Ok("La configuración general se guardó correctamente.");
    }

    public async Task<NotificacionConfiguracionDto> ObtenerNotificacionesAsync(
        CancellationToken cancellationToken = default)
    {
        var configuracion = await _dbContext.ConfiguracionesGenerales
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == ConfiguracionGeneral.IdUnico, cancellationToken);

        return configuracion is null
            ? new NotificacionConfiguracionDto()
            : new NotificacionConfiguracionDto
            {
                AniosVidaUtil = configuracion.AniosVidaUtil,
                EmailsNotificacionBajas = configuracion.EmailsNotificacionBajas,
                EmailsEncargadoAf = configuracion.EmailsEncargadoAf
            };
    }

    public async Task<ResultadoOperacion> GuardarNotificacionesAsync(
        NotificacionConfiguracionDto dto,
        CancellationToken cancellationToken = default)
    {
        var configuracion = await _dbContext.ConfiguracionesGenerales
            .FirstOrDefaultAsync(c => c.Id == ConfiguracionGeneral.IdUnico, cancellationToken);

        if (configuracion is null)
        {
            configuracion = new ConfiguracionGeneral
            {
                Id = ConfiguracionGeneral.IdUnico,
                NombreEmpresa = "Hospital Bendaña",
                ImagenesPath = @"C:\AssetManager\Fotos"
            };

            _dbContext.ConfiguracionesGenerales.Add(configuracion);
        }

        // Solo se tocan los ajustes de notificaciones: empresa, logo y ruta
        // de imágenes quedan intactos.
        configuracion.AniosVidaUtil = dto.AniosVidaUtil;
        configuracion.EmailsNotificacionBajas = Normalizar(dto.EmailsNotificacionBajas);
        configuracion.EmailsEncargadoAf = Normalizar(dto.EmailsEncargadoAf);
        configuracion.FechaModificacion = DateTime.UtcNow;
        configuracion.ModificadoPor = _currentUser.Nombre ?? "Sistema";

        await _dbContext.SaveChangesAsync(cancellationToken);
        InvalidarCache();

        return ResultadoOperacion.Ok("La configuración de notificaciones se guardó correctamente.");
    }

    public void InvalidarCache() => _cache.Remove(ClaveCache);

    private static ConfiguracionGeneralDto Mapear(ConfiguracionGeneral? configuracion)
    {
        if (configuracion is null)
        {
            return CrearPredeterminada();
        }

        return new ConfiguracionGeneralDto
        {
            NombreEmpresa = configuracion.NombreEmpresa,
            Telefono = configuracion.Telefono,
            Direccion = configuracion.Direccion,
            EmailContacto = configuracion.EmailContacto,
            ImagenesPath = configuracion.ImagenesPath,
            LogoPath = configuracion.LogoPath,
            FechaModificacion = configuracion.FechaModificacion,
            ModificadoPor = configuracion.ModificadoPor
        };
    }

    private static ConfiguracionGeneralDto CrearPredeterminada() => new()
    {
        NombreEmpresa = "Hospital Bendaña",
        ImagenesPath = @"C:\AssetManager\Fotos"
    };

    private static ConfiguracionGeneralDto Clonar(ConfiguracionGeneralDto origen) => new()
    {
        NombreEmpresa = origen.NombreEmpresa,
        Telefono = origen.Telefono,
        Direccion = origen.Direccion,
        EmailContacto = origen.EmailContacto,
        ImagenesPath = origen.ImagenesPath,
        LogoPath = origen.LogoPath,
        FechaModificacion = origen.FechaModificacion,
        ModificadoPor = origen.ModificadoPor
    };

    private static string? Normalizar(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
