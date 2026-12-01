namespace AssetManager.Web;

/// <summary>Helpers de presentación compartidos por las vistas.</summary>
public static class Formato
{
    public static string FechaHora(DateTime? fecha)
    {
        if (!fecha.HasValue)
        {
            return "—";
        }

        var utc = DateTime.SpecifyKind(fecha.Value, DateTimeKind.Utc);
        return utc.ToLocalTime().ToString("dd/MM/yyyy HH:mm");
    }

    public static string Fecha(DateTime fecha) => FechaHora(fecha);

    public static string Tamano(int bytes)
    {
        return bytes switch
        {
            < 1024 => $"{bytes} B",
            < 1024 * 1024 => $"{bytes / 1024d:0.#} KB",
            _ => $"{bytes / (1024d * 1024d):0.#} MB"
        };
    }
}
