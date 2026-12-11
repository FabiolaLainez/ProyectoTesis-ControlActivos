using AssetManager.Domain.Security;

namespace AssetManager.Domain.Entities;

public static class TiposNotificacion
{
    public const string FinVidaUtil = "FinVidaUtil";

    /// <summary>Constancia de una baja realizada desde el catálogo de activos.</summary>
    public const string Baja = "Baja";

    public static readonly IReadOnlyList<string> Todas = [FinVidaUtil, Baja];
}

public static class EstadosEnvioNotificacion
{
    public const string Pendiente = "Pendiente";
    public const string Enviada = "Enviada";
    public const string Error = "Error";

    /// <summary>Registro sin correo asociado (constancias de baja del catálogo).</summary>
    public const string SinCorreo = "Sin correo";

    public static readonly IReadOnlyList<string> Todos =
    [
        Pendiente, Enviada, Error, SinCorreo
    ];
}

/// <summary>
/// Estados del flujo de autorización de baja en cascada: primero aprueba el
/// jefe de departamento y después el encargado AF.
/// </summary>
public static class EstadosAutorizacion
{
    /// <summary>Solicitud enviada; espera la aprobación del jefe de área.</summary>
    public const string Pendiente = "Pendiente";

    /// <summary>Aprobada por el jefe; espera la aprobación del encargado AF.</summary>
    public const string PendienteEncargado = "PendienteEncargado";

    public const string Autorizada = "Autorizada";

    public const string Rechazada = "Rechazada";

    /// <summary>Baja ejecutada directamente desde el catálogo (sin flujo en cascada).</summary>
    public const string Ejecutada = "Ejecutada";

    public static readonly IReadOnlyList<string> Todos =
    [
        Pendiente, PendienteEncargado, Autorizada, Rechazada, Ejecutada
    ];

    /// <summary>
    /// Valida que un usuario pueda actuar (aprobar o rechazar) en la etapa
    /// actual del flujo en cascada. Devuelve el mensaje de error o
    /// <c>null</c> cuando está autorizado.
    /// </summary>
    public static string? ValidarEtapa(string estadoAutorizacion, IReadOnlyCollection<string> roles)
    {
        bool TieneRol(string rol) => roles.Contains(rol, StringComparer.OrdinalIgnoreCase);

        return estadoAutorizacion switch
        {
            Pendiente => TieneRol(RolesSistema.Administrador) || TieneRol(RolesSistema.JefeDepartamento)
                ? null
                : "Solo un jefe de área (o el administrador) puede actuar en esta etapa.",
            PendienteEncargado => TieneRol(RolesSistema.Administrador) || TieneRol(RolesSistema.EncargadoAf)
                ? null
                : "Solo el encargado AF (o el administrador) puede actuar en esta etapa.",
            Autorizada => "La baja ya fue autorizada.",
            Rechazada => "La solicitud de baja fue rechazada; genere una nueva notificación si corresponde.",
            Ejecutada => "La baja ya fue ejecutada en el catálogo.",
            _ => "Estado de autorización no reconocido."
        };
    }
}

/// <summary>
/// Alerta de fin de vida útil generada por el sistema. Es la constancia de que
/// la notificación se realizó y de qué correo se envió, por lo que conserva una
/// copia de los datos del activo al momento de generarla y no tiene clave foránea.
/// </summary>
public sealed class Notificacion
{
    public int Id { get; set; }

    public string Tipo { get; set; } = TiposNotificacion.FinVidaUtil;

    public string CodigoActivo { get; set; } = string.Empty;

    public string? DescripcionActivo { get; set; }

    public string? CentroCostosDepartamento { get; set; }

    public string? Responsable { get; set; }

    /// <summary>Estado del activo al momento de generar la alerta (snapshot).</summary>
    public string EstadoActivo { get; set; } = string.Empty;

    /// <summary>Fecha de factura del activo al momento de generar la alerta (snapshot).</summary>
    public DateTime? FechaFactura { get; set; }

    /// <summary>
    /// Fecha de factura más los años de vida útil configurados. Es null en las
    /// constancias de baja de activos sin fecha de factura.
    /// </summary>
    public DateTime? FechaFinVidaUtil { get; set; }

    public string Asunto { get; set; } = string.Empty;

    /// <summary>Cuerpo HTML enviado; se conserva como constancia del mensaje.</summary>
    public string CuerpoHtml { get; set; } = string.Empty;

    /// <summary>Correos destinatarios separados por ';' al momento de generar la alerta o la constancia de baja.</summary>
    public string Destinatarios { get; set; } = string.Empty;

    public string EstadoEnvio { get; set; } = EstadosEnvioNotificacion.Pendiente;

    public string? ErrorEnvio { get; set; }

    public DateTime? FechaEnvio { get; set; }

    /// <summary>Veces que se intentó enviar el correo (generación y reenvíos).</summary>
    public int Intentos { get; set; }

    public DateTime FechaGeneracion { get; set; } = DateTime.UtcNow;

    // ── Autorización de baja (flujo en cascada) ──────────────────────────

    public string EstadoAutorizacion { get; set; } = EstadosAutorizacion.Pendiente;

    /// <summary>Fecha en que se envió la solicitud de autorización al jefe de área.</summary>
    public DateTime? FechaSolicitud { get; set; }

    /// <summary>Nombre y correo del jefe de área que aprobó la etapa 1 (snapshot).</summary>
    public string? JefeApruebaPor { get; set; }

    public DateTime? JefeApruebaFecha { get; set; }

    /// <summary>Nombre y correo del encargado AF que aprobó la etapa 2 (snapshot).</summary>
    public string? EncargadoApruebaPor { get; set; }

    public DateTime? EncargadoApruebaFecha { get; set; }

    public string? RechazoPor { get; set; }

    public DateTime? RechazoFecha { get; set; }

    public string? RechazoMotivo { get; set; }
}
