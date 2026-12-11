namespace AssetManager.Application.Dtos.Notificacion;

public sealed class NotificacionFiltro
{
    /// <summary>Código o descripción del activo.</summary>
    public string? Texto { get; set; }

    public string? EstadoEnvio { get; set; }

    public string? EstadoAutorizacion { get; set; }

    public DateTime? Desde { get; set; }

    public DateTime? Hasta { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 20;
}

public class NotificacionListadoDto
{
    public int Id { get; set; }

    public string Tipo { get; set; } = string.Empty;

    public string CodigoActivo { get; set; } = string.Empty;

    public string? DescripcionActivo { get; set; }

    /// <summary>Null en constancias de baja de activos sin fecha de factura.</summary>
    public DateTime? FechaFinVidaUtil { get; set; }

    public DateTime FechaGeneracion { get; set; }

    public string EstadoEnvio { get; set; } = string.Empty;

    public string Destinatarios { get; set; } = string.Empty;

    public DateTime? FechaEnvio { get; set; }

    public string? ErrorEnvio { get; set; }

    /// <summary>Estado del flujo de autorización de baja en cascada.</summary>
    public string EstadoAutorizacion { get; set; } = string.Empty;
}

public sealed class NotificacionDetalleDto : NotificacionListadoDto
{
    public string? CentroCostosDepartamento { get; set; }

    public string? Responsable { get; set; }

    /// <summary>Estado del activo al momento de generar la alerta.</summary>
    public string EstadoActivo { get; set; } = string.Empty;

    public DateTime? FechaFactura { get; set; }

    public string Asunto { get; set; } = string.Empty;

    public string CuerpoHtml { get; set; } = string.Empty;

    public int Intentos { get; set; }

    /// <summary>Días que faltaban para el fin de la vida útil al generarse la alerta.</summary>
    public int? DiasRestantesGeneracion =>
        FechaFinVidaUtil is { } fechaFin ? (fechaFin.Date - FechaGeneracion.Date).Days : (int?)null;

    // ── Autorización de baja ────────────────────────────────────────────

    public DateTime? FechaSolicitud { get; set; }

    public string? JefeApruebaPor { get; set; }

    public DateTime? JefeApruebaFecha { get; set; }

    public string? EncargadoApruebaPor { get; set; }

    public DateTime? EncargadoApruebaFecha { get; set; }

    public string? RechazoPor { get; set; }

    public DateTime? RechazoFecha { get; set; }

    public string? RechazoMotivo { get; set; }
}

public sealed class NotificacionOpcionesFiltroDto
{
    public IReadOnlyList<string> EstadosEnvio { get; set; } = [];

    public IReadOnlyList<string> EstadosAutorizacion { get; set; } = [];
}

/// <summary>Alerta activa que muestra la campana de la barra superior.</summary>
public sealed class AlertaActivaDto
{
    public int NotificacionId { get; set; }

    public string CodigoActivo { get; set; } = string.Empty;

    public string? DescripcionActivo { get; set; }

    public DateTime FechaFinVidaUtil { get; set; }

    /// <summary>Días restantes; negativo cuando la fecha de fin ya pasó.</summary>
    public int DiasRestantes { get; set; }
}

public sealed class ResumenAlertasDto
{
    /// <summary>Total de alertas activas (el activo aún no se ha dado de baja).</summary>
    public int Total { get; set; }

    /// <summary>Primeras alertas ordenadas por urgencia para el desplegable.</summary>
    public IReadOnlyList<AlertaActivaDto> Recientes { get; set; } = [];
}
