namespace AssetManager.Infrastructure.Configuration;

/// <summary>Configuración del proveedor de envío de correos del sistema.</summary>
public sealed class EmailOptions
{
    public const string Seccion = "Email";

    /// <summary>Proveedor que envía por el servidor SMTP configurado.</summary>
    public const string ProveedorSmtp = "Smtp";

    /// <summary>Proveedor que guarda los correos en la carpeta local (sin servidor).</summary>
    public const string ProveedorArchivo = "Archivo";

    /// <summary>
    /// Proveedor de envío: <see cref="ProveedorSmtp"/> o <see cref="ProveedorArchivo"/>.
    /// Si no se indica, se usa <see cref="ProveedorArchivo"/>.
    /// </summary>
    public string Proveedor { get; set; } = ProveedorArchivo;

    /// <summary>Servidor SMTP. Obligatorio cuando <see cref="Proveedor"/> es <see cref="ProveedorSmtp"/>.</summary>
    public string? Host { get; set; }

    public int Port { get; set; } = 587;

    public string? Usuario { get; set; }

    public string? Password { get; set; }

    /// <summary>
    /// Dirección que envía los correos. Es obligatoria: no hay valor por defecto
    /// en el código y la aplicación no arranca sin <c>Email:Remitente</c>.
    /// </summary>
    public string Remitente { get; set; } = string.Empty;

    public string NombreRemitente { get; set; } = "AHISA-ACTIVOS";

    /// <summary>
    /// Habilita STARTTLS (cifrado TLS) en la conexión SMTP. Es obligatorio en
    /// el puerto587 de Office365; con <c>false</c> el envío va en texto plano
    /// y el servidor lo rechaza.
    /// </summary>
    public bool UsarTls { get; set; } = true;

    /// <summary>Carpeta donde se guardan los correos cuando no hay SMTP configurado.</summary>
    public string CarpetaLocal { get; set; } = "App_Data/correos";
}
