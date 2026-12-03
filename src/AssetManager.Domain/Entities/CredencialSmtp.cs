namespace AssetManager.Domain.Entities;

/// <summary>
/// Secreto SMTP de la aplicación: la contraseña vive solo en la base de
/// datos para no viajar en <c>appsettings.json</c> ni en el historial de Git.
/// Es una tabla de un único registro (Id = 1) y <b>no</b> implementa
/// <see cref="IAuditable"/>: así la contraseña nunca aparece en la bitácora
/// de auditoría.
/// </summary>
public sealed class CredencialSmtp
{
    public const int IdUnico = 1;

    public int Id { get; set; } = IdUnico;

    /// <summary>Contraseña del usuario SMTP; vacía si aún no se ha configurado.</summary>
    public string Password { get; set; } = string.Empty;

    public DateTime FechaModificacion { get; set; } = DateTime.UtcNow;
}
