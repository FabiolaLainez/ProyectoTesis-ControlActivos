using AssetManager.Application.Calculos;
using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Auditoria;
using AssetManager.Application.Dtos.Notificacion;
using AssetManager.Application.Interfaces;
using AssetManager.Domain.Entities;
using AssetManager.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace AssetManager.Infrastructure.Services;

public sealed class NotificacionService : INotificacionService
{
    private const string EstadoActivoBaja = "Baja";
    private const string ClaveUrlBase = "Notificaciones:UrlBase";

    private readonly ApplicationDbContext _dbContext;
    private readonly IEmailSender _emailSender;
    private readonly IAuditoriaService _auditoria;
    private readonly IConfiguration _configuration;
    private readonly ILogger<NotificacionService> _logger;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public NotificacionService(
        ApplicationDbContext dbContext,
        IEmailSender emailSender,
        IAuditoriaService auditoria,
        IConfiguration configuration,
        ILogger<NotificacionService> logger,
        IHttpContextAccessor httpContextAccessor)
    {
        _dbContext = dbContext;
        _emailSender = emailSender;
        _auditoria = auditoria;
        _configuration = configuration;
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<int> GenerarAlertasVidaUtilAsync(CancellationToken cancellationToken = default)
    {
        var configuracion = await _dbContext.ConfiguracionesGenerales
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == ConfiguracionGeneral.IdUnico, cancellationToken);

        var aniosVidaUtil = configuracion?.AniosVidaUtil is > 0
            ? configuracion.AniosVidaUtil
            : VidaUtilCalculadora.AniosVidaUtilPredeterminados;

        // La solicitud de autorización (etapa 1) sale hacia los jefes de área.
        var jefes = ListaCorreos.Separar(configuracion?.EmailsNotificacionBajas);

        var hoy = DateTime.UtcNow;

        var candidatos = await _dbContext.Activos
            .AsNoTracking()
            .Where(a => a.FechaFactura != null && a.Estado != EstadoActivoBaja)
            .Select(a => new
            {
                a.Codigo,
                a.DescripcionEquipo,
                a.CentroCostosDepartamento,
                a.Responsable,
                a.Estado,
                a.FechaFactura
            })
            .ToListAsync(cancellationToken);

        var yaNotificados = (await _dbContext.Notificaciones
                .AsNoTracking()
                .Where(n => n.Tipo == TiposNotificacion.FinVidaUtil)
                .Select(n => n.CodigoActivo)
                .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.Ordinal);

        var nuevas = new List<Notificacion>();

        foreach (var activo in candidatos)
        {
            if (yaNotificados.Contains(activo.Codigo))
            {
                continue;
            }

            var fechaFin = VidaUtilCalculadora.CalcularFechaFin(
                activo.FechaFactura!.Value,
                aniosVidaUtil);

            if (!VidaUtilCalculadora.DebeAlertar(fechaFin, hoy))
            {
                continue;
            }

            var notificacion = new Notificacion
            {
                Tipo = TiposNotificacion.FinVidaUtil,
                CodigoActivo = activo.Codigo,
                DescripcionActivo = activo.DescripcionEquipo,
                CentroCostosDepartamento = activo.CentroCostosDepartamento,
                Responsable = activo.Responsable,
                EstadoActivo = activo.Estado,
                FechaFactura = activo.FechaFactura,
                FechaFinVidaUtil = fechaFin,
                EstadoAutorizacion = EstadosAutorizacion.Pendiente,
                FechaSolicitud = hoy,
                Destinatarios = string.Join("; ", jefes)
            };

            // El asunto no depende del Id; el cuerpo sí (el enlace de
            // autorización), así que se construye después de guardar.
            notificacion.Asunto = AsuntoSolicitud(notificacion, etapa: 1);

            nuevas.Add(notificacion);
        }

        if (nuevas.Count == 0)
        {
            return 0;
        }

        // Primero se persiste la constancia; recién entonces el registro tiene
        // su Id real y se arma el cuerpo con el enlace correcto. El envío se
        // intenta después para que un fallo de correo no pierda la notificación.
        _dbContext.Notificaciones.AddRange(nuevas);
        await _dbContext.SaveChangesAsync(cancellationToken);

        foreach (var notificacion in nuevas)
        {
            notificacion.CuerpoHtml = ConstruirCuerpoSolicitud(
                notificacion, etapa: 1, hoy, UrlAutorizacion());

            await EnviarAsync(notificacion, jefes, cancellationToken);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return nuevas.Count;
    }

    public async Task<PagedResult<NotificacionListadoDto>> BuscarAsync(
        NotificacionFiltro filtro,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(filtro.Page, 1);
        var pageSize = Math.Clamp(filtro.PageSize, 1, 100);

        var query = _dbContext.Notificaciones.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            var texto = filtro.Texto.Trim();
            query = query.Where(n =>
                n.CodigoActivo.Contains(texto)
                || (n.DescripcionActivo != null && n.DescripcionActivo.Contains(texto)));
        }

        if (!string.IsNullOrWhiteSpace(filtro.EstadoEnvio))
        {
            var estado = filtro.EstadoEnvio.Trim();
            query = query.Where(n => n.EstadoEnvio == estado);
        }

        if (!string.IsNullOrWhiteSpace(filtro.EstadoAutorizacion))
        {
            var estadoAutorizacion = filtro.EstadoAutorizacion.Trim();
            query = query.Where(n => n.EstadoAutorizacion == estadoAutorizacion);
        }

        if (filtro.Desde.HasValue)
        {
            var desde = DateTime.SpecifyKind(filtro.Desde.Value.Date, DateTimeKind.Utc);
            query = query.Where(n => n.FechaGeneracion >= desde);
        }

        if (filtro.Hasta.HasValue)
        {
            var hasta = DateTime.SpecifyKind(filtro.Hasta.Value.Date.AddDays(1), DateTimeKind.Utc);
            query = query.Where(n => n.FechaGeneracion < hasta);
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(n => n.FechaGeneracion)
            .ThenByDescending(n => n.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(n => new NotificacionListadoDto
            {
                Id = n.Id,
                Tipo = n.Tipo,
                CodigoActivo = n.CodigoActivo,
                DescripcionActivo = n.DescripcionActivo,
                FechaFinVidaUtil = n.FechaFinVidaUtil,
                FechaGeneracion = n.FechaGeneracion,
                EstadoEnvio = n.EstadoEnvio,
                Destinatarios = n.Destinatarios,
                FechaEnvio = n.FechaEnvio,
                ErrorEnvio = n.ErrorEnvio,
                EstadoAutorizacion = n.EstadoAutorizacion
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<NotificacionListadoDto>(items, page, pageSize, total);
    }

    public async Task<NotificacionDetalleDto?> ObtenerAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Notificaciones
            .AsNoTracking()
            .Where(n => n.Id == id)
            .Select(n => new NotificacionDetalleDto
            {
                Id = n.Id,
                Tipo = n.Tipo,
                CodigoActivo = n.CodigoActivo,
                DescripcionActivo = n.DescripcionActivo,
                CentroCostosDepartamento = n.CentroCostosDepartamento,
                Responsable = n.Responsable,
                EstadoActivo = n.EstadoActivo,
                FechaFactura = n.FechaFactura,
                FechaFinVidaUtil = n.FechaFinVidaUtil,
                FechaGeneracion = n.FechaGeneracion,
                EstadoEnvio = n.EstadoEnvio,
                Destinatarios = n.Destinatarios,
                FechaEnvio = n.FechaEnvio,
                ErrorEnvio = n.ErrorEnvio,
                Asunto = n.Asunto,
                CuerpoHtml = n.CuerpoHtml,
                Intentos = n.Intentos,
                EstadoAutorizacion = n.EstadoAutorizacion,
                FechaSolicitud = n.FechaSolicitud,
                JefeApruebaPor = n.JefeApruebaPor,
                JefeApruebaFecha = n.JefeApruebaFecha,
                EncargadoApruebaPor = n.EncargadoApruebaPor,
                EncargadoApruebaFecha = n.EncargadoApruebaFecha,
                RechazoPor = n.RechazoPor,
                RechazoFecha = n.RechazoFecha,
                RechazoMotivo = n.RechazoMotivo
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<NotificacionOpcionesFiltroDto> ObtenerOpcionesAsync(
        CancellationToken cancellationToken = default)
    {
        var estadosEnvio = await _dbContext.Notificaciones
            .AsNoTracking()
            .Select(n => n.EstadoEnvio)
            .Distinct()
            .ToListAsync(cancellationToken);

        var estadosAutorizacion = await _dbContext.Notificaciones
            .AsNoTracking()
            .Select(n => n.EstadoAutorizacion)
            .Distinct()
            .ToListAsync(cancellationToken);

        return new NotificacionOpcionesFiltroDto
        {
            EstadosEnvio = estadosEnvio
                .Union(EstadosEnvioNotificacion.Todos, StringComparer.OrdinalIgnoreCase)
                .OrderBy(estado => estado, StringComparer.OrdinalIgnoreCase)
                .ToList(),
            EstadosAutorizacion = estadosAutorizacion
                .Union(EstadosAutorizacion.Todos, StringComparer.OrdinalIgnoreCase)
                .OrderBy(estado => estado, StringComparer.OrdinalIgnoreCase)
                .ToList()
        };
    }

    public async Task<ResultadoOperacion> ReenviarAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var notificacion = await _dbContext.Notificaciones
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

        if (notificacion is null)
        {
            return ResultadoOperacion.Error("La notificación no existe.");
        }

        if (notificacion.Tipo == TiposNotificacion.Baja)
        {
            return ResultadoOperacion.Error(
                "Esta constancia de baja no tiene correo asociado; no hay nada que reenviar.");
        }

        var (destinatarios, asunto, cuerpo) = await PrepararCorreo(notificacion);

        if (destinatarios.Count == 0)
        {
            return ResultadoOperacion.Error(
                "No hay correos destinatarios configurados. Agréguelos en Configuración general y vuelva a intentarlo.");
        }

        notificacion.Asunto = asunto;
        notificacion.CuerpoHtml = cuerpo;
        notificacion.Destinatarios = string.Join("; ", destinatarios);

        await EnviarAsync(notificacion, destinatarios, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return notificacion.EstadoEnvio == EstadosEnvioNotificacion.Enviada
            ? ResultadoOperacion.Ok("El correo de la notificación se reenvió correctamente.")
            : ResultadoOperacion.Error(
                notificacion.ErrorEnvio ?? "No se pudo enviar el correo. Intente nuevamente.");
    }

    // ── Constancia de baja (catálogo) ───────────────────────────────────

    public async Task RegistrarConstanciaBajaAsync(
        Activo activo,
        CancellationToken cancellationToken = default)
    {
        var codigo = activo.Codigo;

        // Una sola constancia por activo: si ya existe, no se duplica.
        var yaRegistrada = await _dbContext.Notificaciones
            .AsNoTracking()
            .AnyAsync(
                n => n.Tipo == TiposNotificacion.Baja && n.CodigoActivo == codigo,
                cancellationToken);

        if (yaRegistrada)
        {
            return;
        }

        var configuracion = await _dbContext.ConfiguracionesGenerales
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == ConfiguracionGeneral.IdUnico, cancellationToken);

        var aniosVidaUtil = configuracion?.AniosVidaUtil is > 0
            ? configuracion.AniosVidaUtil
            : VidaUtilCalculadora.AniosVidaUtilPredeterminados;

        // Se registra a quién corresponde notificar la baja (jefes de área y
        // encargado AF), aunque la constancia no envía ningún correo.
        var destinatarios = ListaCorreos.Separar(configuracion?.EmailsNotificacionBajas)
            .Concat(ListaCorreos.Separar(configuracion?.EmailsEncargadoAf))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var notificacion = new Notificacion
        {
            Tipo = TiposNotificacion.Baja,
            CodigoActivo = activo.Codigo,
            DescripcionActivo = activo.DescripcionEquipo,
            CentroCostosDepartamento = activo.CentroCostosDepartamento,
            Responsable = activo.Responsable,
            EstadoActivo = activo.Estado,
            FechaFactura = activo.FechaFactura,
            FechaFinVidaUtil = activo.FechaFactura is { } fechaFactura
                ? VidaUtilCalculadora.CalcularFechaFin(fechaFactura, aniosVidaUtil)
                : null,
            Asunto = $"Baja registrada: {activo.Codigo} — {activo.DescripcionEquipo}",
            CuerpoHtml = string.Empty,
            Destinatarios = string.Join("; ", destinatarios),
            EstadoEnvio = EstadosEnvioNotificacion.SinCorreo,
            EstadoAutorizacion = EstadosAutorizacion.Ejecutada,
            FechaGeneracion = DateTime.UtcNow
        };

        _dbContext.Notificaciones.Add(notificacion);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<ResultadoOperacion> AutorizarAsync(
        int id,
        string aprobador,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default)
    {
        var notificacion = await _dbContext.Notificaciones
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

        if (notificacion is null)
        {
            return ResultadoOperacion.Error("La notificación no existe.");
        }

        var error = EstadosAutorizacion.ValidarEtapa(notificacion.EstadoAutorizacion, roles);

        if (error is not null)
        {
            return ResultadoOperacion.Error(error);
        }

        var ahora = DateTime.UtcNow;
        var eraEtapaJefe = notificacion.EstadoAutorizacion == EstadosAutorizacion.Pendiente;

        if (eraEtapaJefe)
        {
            notificacion.JefeApruebaPor = aprobador;
            notificacion.JefeApruebaFecha = ahora;
            notificacion.EstadoAutorizacion = EstadosAutorizacion.PendienteEncargado;
        }
        else
        {
            notificacion.EncargadoApruebaPor = aprobador;
            notificacion.EncargadoApruebaFecha = ahora;
            notificacion.EstadoAutorizacion = EstadosAutorizacion.Autorizada;
        }

        await _auditoria.RegistrarAsync(
            new RegistroAuditoria(
                AccionesAuditoria.Editar,
                nameof(Notificacion),
                id.ToString(),
                Notas: eraEtapaJefe
                    ? "Etapa 1 de autorización de baja aprobada por el jefe de área"
                    : "Etapa 2 de autorización de baja aprobada por el encargado AF",
                UsuarioNombre: aprobador),
            cancellationToken);

        // La constancia se persiste antes de enviar el correo.
        await _dbContext.SaveChangesAsync(cancellationToken);

        var (destinatarios, asunto, cuerpo) = await PrepararCorreo(notificacion);
        notificacion.Asunto = asunto;
        notificacion.CuerpoHtml = cuerpo;
        notificacion.Destinatarios = string.Join("; ", destinatarios);

        await EnviarAsync(notificacion, destinatarios, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        if (notificacion.EstadoEnvio != EstadosEnvioNotificacion.Enviada)
        {
            return ResultadoOperacion.Ok(
                "La autorización quedó registrada, pero no se pudo enviar el correo de la etapa siguiente. "
                + "Puede reintentarlo desde «Reenviar correo».");
        }

        return ResultadoOperacion.Ok(eraEtapaJefe
            ? "Aprobación registrada. Ahora corresponde al encargado AF."
            : "Baja autorizada. El encargado AF debe realizar el chequeo físico y dar de baja el activo.");
    }

    public async Task<ResultadoOperacion> RechazarAsync(
        int id,
        string aprobador,
        IReadOnlyCollection<string> roles,
        string motivo,
        CancellationToken cancellationToken = default)
    {
        motivo = motivo?.Trim() ?? string.Empty;

        if (motivo.Length == 0)
        {
            return ResultadoOperacion.Error("Debe indicar un motivo de rechazo.");
        }

        var notificacion = await _dbContext.Notificaciones
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

        if (notificacion is null)
        {
            return ResultadoOperacion.Error("La notificación no existe.");
        }

        var error = EstadosAutorizacion.ValidarEtapa(notificacion.EstadoAutorizacion, roles);

        if (error is not null)
        {
            return ResultadoOperacion.Error(error);
        }

        notificacion.EstadoAutorizacion = EstadosAutorizacion.Rechazada;
        notificacion.RechazoPor = aprobador;
        notificacion.RechazoFecha = DateTime.UtcNow;
        notificacion.RechazoMotivo = motivo.Length > 500 ? motivo[..500] : motivo;

        await _auditoria.RegistrarAsync(
            new RegistroAuditoria(
                AccionesAuditoria.Editar,
                nameof(Notificacion),
                id.ToString(),
                Notas: $"Solicitud de baja rechazada. Motivo: {notificacion.RechazoMotivo}",
                UsuarioNombre: aprobador),
            cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);

        var (destinatarios, asunto, cuerpo) = await PrepararCorreo(notificacion);
        notificacion.Asunto = asunto;
        notificacion.CuerpoHtml = cuerpo;
        notificacion.Destinatarios = string.Join("; ", destinatarios);

        await EnviarAsync(notificacion, destinatarios, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return ResultadoOperacion.Ok("La solicitud de baja fue rechazada y se notificó a los destinatarios.");
    }

    public async Task<ResumenAlertasDto> ObtenerResumenAlertasAsync(
        CancellationToken cancellationToken = default)
    {
        var hoy = DateTime.UtcNow;

        // Una alerta sigue "activa" mientras el activo no se dé de baja; si el
        // activo ya no existe en el catálogo, tampoco se muestra.
        var activas = await (
            from notificacion in _dbContext.Notificaciones.AsNoTracking()
            join activo in _dbContext.Activos.AsNoTracking()
                on notificacion.CodigoActivo equals activo.Codigo
            where notificacion.Tipo == TiposNotificacion.FinVidaUtil
                && notificacion.FechaFinVidaUtil != null
                && activo.Estado != EstadoActivoBaja
            orderby notificacion.FechaFinVidaUtil
            select new
            {
                notificacion.Id,
                notificacion.CodigoActivo,
                notificacion.DescripcionActivo,
                notificacion.FechaFinVidaUtil
            })
            .ToListAsync(cancellationToken);

        return new ResumenAlertasDto
        {
            Total = activas.Count,
            Recientes = activas
                .Take(5)
                .Select(alerta => new AlertaActivaDto
                {
                    NotificacionId = alerta.Id,
                    CodigoActivo = alerta.CodigoActivo,
                    DescripcionActivo = alerta.DescripcionActivo,
                    FechaFinVidaUtil = alerta.FechaFinVidaUtil!.Value,
                    DiasRestantes = (alerta.FechaFinVidaUtil.Value.Date - hoy.Date).Days
                })
                .ToList()
        };
    }

    // ── Correo según el estado de la autorización ───────────────────────

    /// <summary>
    /// Prepara destinatarios, asunto y cuerpo según la etapa actual del flujo:
    /// solicitud 1 (jefes), solicitud 2 (encargado AF), confirmación o rechazo.
    /// Si faltan correos configurados, usa los destinatarios originales.
    /// </summary>
    private async Task<(IReadOnlyList<string> Destinatarios, string Asunto, string Cuerpo)>
        PrepararCorreo(Notificacion notificacion)
    {
        var configuracion = await _dbContext.ConfiguracionesGenerales
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == ConfiguracionGeneral.IdUnico);

        var jefes = ListaCorreos.Separar(configuracion?.EmailsNotificacionBajas);
        var encargado = ListaCorreos.Separar(configuracion?.EmailsEncargadoAf);
        var hoy = DateTime.UtcNow;

        switch (notificacion.EstadoAutorizacion)
        {
            case EstadosAutorizacion.Pendiente:
                {
                    var destinatarios = jefes.Count > 0
                        ? jefes
                        : ListaCorreos.Separar(notificacion.Destinatarios);

                    return (
                        destinatarios,
                        AsuntoSolicitud(notificacion, etapa: 1),
                        ConstruirCuerpoSolicitud(notificacion, etapa: 1, hoy, UrlAutorizacion()));
                }
            case EstadosAutorizacion.PendienteEncargado:
                {
                    var destinatarios = encargado.Count > 0
                        ? encargado
                        : ListaCorreos.Separar(notificacion.Destinatarios);

                    return (
                        destinatarios,
                        AsuntoSolicitud(notificacion, etapa: 2),
                        ConstruirCuerpoSolicitud(notificacion, etapa: 2, hoy, UrlAutorizacion()));
                }
            case EstadosAutorizacion.Autorizada:
                {
                    var destinatarios = jefes
                        .Concat(encargado)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToList();

                    return (
                        destinatarios,
                        $"Baja autorizada: {notificacion.CodigoActivo} — {notificacion.DescripcionActivo}",
                        ConstruirCuerpoConfirmacion(notificacion));
                }
            default:
                {
                    var destinatarios = jefes
                        .Concat(encargado)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToList();

                    return (
                        destinatarios,
                        $"Baja rechazada: {notificacion.CodigoActivo} — {notificacion.DescripcionActivo}",
                        ConstruirCuerpoRechazo(notificacion));
                }
        }
    }

    /// <summary>
    /// URL base para los enlaces de los correos. Cuando el correo nace de una
    /// acción de la interfaz (autorizar, rechazar, reenviar) se usa el host y
    /// scheme de la petición actual; en la generación automática (sin
    /// petición) se usa la URL base configurada.
    /// </summary>
    private string? UrlAutorizacion()
    {
        var contexto = _httpContextAccessor.HttpContext;

        if (contexto is not null)
        {
            return $"{contexto.Request.Scheme}://{contexto.Request.Host.Value}";
        }

        return _configuration[ClaveUrlBase]?.Trim().TrimEnd('/');
    }

    private static string AsuntoSolicitud(Notificacion notificacion, int etapa) =>
        $"Solicitud de autorización de baja ({etapa}/2): {notificacion.CodigoActivo} — {notificacion.DescripcionActivo}";

    /// <summary>
    /// Texto del botón del correo según la etapa: el jefe autoriza; una vez
    /// aprobada la etapa1, el mensaje del encargado invita a revisar y
    /// realizar la baja.
    /// </summary>
    private static string TextoBoton(int etapa) =>
        etapa == 2 ? "Revisar y realizar baja" : "Revisar y autorizar la baja";

    private string ConstruirCuerpoSolicitud(
        Notificacion notificacion,
        int etapa,
        DateTime hoy,
        string? urlAutorizacion)
    {
        var fechaFin = notificacion.FechaFinVidaUtil ?? DateTime.MinValue;
        var dias = VidaUtilCalculadora.CalcularDiasRestantes(fechaFin, hoy);
        var mensajeDias = dias >= 0
            ? $"Quedan <b>{dias} días</b> para esa fecha."
            : $"La fecha pasó hace <b>{Math.Abs(dias)} días</b>; el activo no se ha dado de baja.";

        var etapaTexto = etapa == 1
            ? "Etapa 1 de 2: corresponde al <b>jefe de área</b> autorizar."
            : "Etapa 2 de 2: corresponde al <b>encargado AF</b> autorizar tras el visto bueno del jefe de área.";

        var aprobacionJefe = etapa == 2 && notificacion.JefeApruebaPor is not null
            ? $"<p>Aprobado por el jefe de área: <b>{notificacion.JefeApruebaPor}</b> "
              + $"el {notificacion.JefeApruebaFecha:dd/MM/yyyy HH:mm}.</p>"
            : string.Empty;

        var enlace = string.IsNullOrWhiteSpace(urlAutorizacion) || notificacion.Id == 0
            ? "<p>Acceda a <b>Notificaciones</b> en el sistema para autorizar.</p>"
            : $"""
               <p><a href="{urlAutorizacion}/Notificaciones/Detalle/{notificacion.Id}"
                     style="background:#0d6efd;color:#ffffff;padding:10px 18px;border-radius:8px;
                            text-decoration:none;display:inline-block;font-weight:bold;">
                 {TextoBoton(etapa)}
               </a></p>
               <p style="font-size:12px;color:#6b7280;">Si el botón no funciona, copie esta dirección: {urlAutorizacion}/Notificaciones/Detalle/{notificacion.Id}</p>
               """;

        return $"""
            <p>{etapaTexto}</p>
            <p>Se solicita la autorización para dar de baja el siguiente activo:</p>
            <ul>
              <li><b>Código:</b> {notificacion.CodigoActivo}</li>
              <li><b>Equipo:</b> {notificacion.DescripcionActivo}</li>
              <li><b>Departamento:</b> {notificacion.CentroCostosDepartamento}</li>
              <li><b>Responsable:</b> {notificacion.Responsable}</li>
              <li><b>Fecha de factura:</b> {(notificacion.FechaFactura.HasValue ? notificacion.FechaFactura.Value.ToString("dd/MM/yyyy") : "—")}</li>
              <li><b>Fecha de fin de vida útil:</b> {notificacion.FechaFinVidaUtil:dd/MM/yyyy}</li>
            </ul>
            <p>{mensajeDias}</p>
            {aprobacionJefe}
            {enlace}
            <p>Se recomienda evaluar y realizar la baja del equipo.</p>
            """;
    }

    private static string ConstruirCuerpoConfirmacion(Notificacion notificacion) =>
        $"""
        <p>La baja del siguiente activo fue <b>autorizada en sus dos etapas</b>:</p>
        <ul>
          <li><b>Código:</b> {notificacion.CodigoActivo}</li>
          <li><b>Equipo:</b> {notificacion.DescripcionActivo}</li>
          <li><b>Departamento:</b> {notificacion.CentroCostosDepartamento}</li>
          <li><b>Responsable:</b> {notificacion.Responsable}</li>
          <li><b>Fecha de fin de vida útil:</b> {notificacion.FechaFinVidaUtil:dd/MM/yyyy}</li>
        </ul>
        <p>Etapa 1 — Jefe de área: <b>{notificacion.JefeApruebaPor}</b>
          el {notificacion.JefeApruebaFecha:dd/MM/yyyy HH:mm}.</p>
        <p>Etapa 2 — Encargado AF: <b>{notificacion.EncargadoApruebaPor}</b>
          el {notificacion.EncargadoApruebaFecha:dd/MM/yyyy HH:mm}.</p>
        <p>El encargado AF debe realizar el chequeo físico y proceder a dar de baja el activo en el catálogo.</p>
        """;

    private static string ConstruirCuerpoRechazo(Notificacion notificacion) =>
        $"""
        <p>La solicitud de baja del siguiente activo fue <b>rechazada</b>:</p>
        <ul>
          <li><b>Código:</b> {notificacion.CodigoActivo}</li>
          <li><b>Equipo:</b> {notificacion.DescripcionActivo}</li>
          <li><b>Rechazada por:</b> {notificacion.RechazoPor}</li>
          <li><b>Fecha:</b> {notificacion.RechazoFecha:dd/MM/yyyy HH:mm}</li>
          <li><b>Motivo:</b> {notificacion.RechazoMotivo}</li>
        </ul>
        <p>El activo no se da de baja. Si corresponde, genere una nueva solicitud desde el sistema.</p>
        """;

    // ── Envío y utilidades ──────────────────────────────────────────────

    private async Task EnviarAsync(
        Notificacion notificacion,
        IReadOnlyCollection<string> destinatarios,
        CancellationToken cancellationToken)
    {
        notificacion.Intentos++;

        if (destinatarios.Count == 0)
        {
            notificacion.EstadoEnvio = EstadosEnvioNotificacion.Error;
            notificacion.ErrorEnvio =
                "No hay correos destinatarios configurados para las solicitudes de baja.";
            return;
        }

        var fallidos = new List<string>();

        foreach (var destinatario in destinatarios)
        {
            try
            {
                await _emailSender.EnviarAsync(
                    destinatario,
                    notificacion.Asunto,
                    notificacion.CuerpoHtml,
                    cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                fallidos.Add(destinatario);
                _logger.LogError(ex,
                    "No se pudo enviar la notificación {NotificacionId} a {Destinatario}.",
                    notificacion.Id, destinatario);
            }
        }

        if (fallidos.Count == 0)
        {
            notificacion.EstadoEnvio = EstadosEnvioNotificacion.Enviada;
            notificacion.FechaEnvio = DateTime.UtcNow;
            notificacion.ErrorEnvio = null;
        }
        else
        {
            notificacion.EstadoEnvio = EstadosEnvioNotificacion.Error;
            notificacion.ErrorEnvio = fallidos.Count == destinatarios.Count
                ? $"No se pudo enviar el correo a: {string.Join(", ", fallidos)}."
                : $"Envío parcial. No se pudo enviar a: {string.Join(", ", fallidos)}.";
        }
    }
}
