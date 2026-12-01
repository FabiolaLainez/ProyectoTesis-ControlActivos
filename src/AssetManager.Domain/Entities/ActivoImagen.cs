namespace AssetManager.Domain.Entities;

/// <summary>
/// Imagen de un activo. <see cref="Ruta"/> es relativa a la carpeta configurada en
/// <c>ConfiguracionGeneral.ImagenesPath</c> (por ejemplo, "383/9f2c...a1.png").
/// </summary>
public sealed class ActivoImagen
{
    public int Id { get; set; }

    public int ActivoId { get; set; }

    public string Ruta { get; set; } = string.Empty;

    /// <summary>Posición en la galería; 1 es la imagen principal.</summary>
    public int Orden { get; set; }

    public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;

    public Activo Activo { get; set; } = null!;
}
