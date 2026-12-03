namespace AssetManager.Application.Calculos;

/// <summary>
/// Reglas de la alerta de fin de vida útil: la fecha se calcula desde la fecha
/// de factura del activo más los años de vida útil configurados.
/// </summary>
public static class VidaUtilCalculadora
{
    /// <summary>
    /// Días de anticipación con que se avisa antes de la fecha de fin de vida útil.
    /// </summary>
    public const int DiasAnticipacionBaja = 30;

    /// <summary>Años de vida útil usados cuando la configuración no define otro valor.</summary>
    public const int AniosVidaUtilPredeterminados = 5;

    public static DateTime CalcularFechaFin(DateTime fechaFactura, int aniosVidaUtil) =>
        fechaFactura.AddYears(Math.Max(aniosVidaUtil, 1));

    public static int CalcularDiasRestantes(DateTime fechaFinVidaUtil, DateTime hoy) =>
        (fechaFinVidaUtil.Date - hoy.Date).Days;

    /// <summary>
    /// Indica si el activo entró en la ventana de alerta: faltan
    /// <see cref="DiasAnticipacionBaja"/> días o menos para la fecha de fin,
    /// o esa fecha ya pasó (el activo nunca se dio de baja).
    /// </summary>
    public static bool DebeAlertar(DateTime? fechaFinVidaUtil, DateTime hoy) =>
        fechaFinVidaUtil is { } fechaFin
        && fechaFin.Date.AddDays(-DiasAnticipacionBaja) <= hoy.Date;
}
