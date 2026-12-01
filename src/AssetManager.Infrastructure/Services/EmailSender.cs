using System.Globalization;
using System.Net;
using System.Net.Mail;
using System.Text;
using AssetManager.Application.Interfaces;
using AssetManager.Infrastructure.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AssetManager.Infrastructure.Services;

/// <summary>
/// Envía correos según el proveedor configurado en <see cref="EmailOptions.Proveedor"/>:
/// "Smtp" usa el servidor SMTP y "Archivo" guarda el mensaje en una carpeta local
/// (fuera de wwwroot) para poder probar el flujo sin un servidor de correo.
/// </summary>
public sealed class EmailSender : IEmailSender
{
    private readonly EmailOptions _opciones;
    private readonly ILogger<EmailSender> _logger;
    private readonly string _carpetaLocal;

    public EmailSender(
        IOptions<EmailOptions> opciones,
        IHostEnvironment entorno,
        ILogger<EmailSender> logger)
    {
        _opciones = opciones.Value;
        _logger = logger;
        _carpetaLocal = Path.IsPathRooted(_opciones.CarpetaLocal)
            ? _opciones.CarpetaLocal
            : Path.Combine(entorno.ContentRootPath, _opciones.CarpetaLocal);
    }

    public async Task EnviarAsync(
        string destinatario,
        string asunto,
        string cuerpoHtml,
        CancellationToken cancellationToken = default)
    {
        var proveedor = _opciones.Proveedor?.Trim();

        if (string.IsNullOrWhiteSpace(proveedor)
            || string.Equals(proveedor, EmailOptions.ProveedorArchivo, StringComparison.OrdinalIgnoreCase))
        {
            await GuardarEnCarpetaLocalAsync(destinatario, asunto, cuerpoHtml, cancellationToken);
            return;
        }

        if (string.Equals(proveedor, EmailOptions.ProveedorSmtp, StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(_opciones.Host))
            {
                throw new InvalidOperationException(
                    "El proveedor de correo está configurado como SMTP pero falta el servidor (Email:Host).");
            }

            await EnviarPorSmtpAsync(destinatario, asunto, cuerpoHtml, cancellationToken);
            return;
        }

        throw new InvalidOperationException(
            $"Valor no válido para Email:Proveedor: '{_opciones.Proveedor}'. " +
            $"Use '{EmailOptions.ProveedorSmtp}' o '{EmailOptions.ProveedorArchivo}'.");
    }

    private async Task EnviarPorSmtpAsync(
        string destinatario,
        string asunto,
        string cuerpoHtml,
        CancellationToken cancellationToken)
    {
        try
        {
            using var mensaje = new MailMessage
            {
                From = new MailAddress(_opciones.Remitente, _opciones.NombreRemitente),
                Subject = asunto,
                Body = cuerpoHtml,
                IsBodyHtml = true,
                SubjectEncoding = Encoding.UTF8,
                BodyEncoding = Encoding.UTF8
            };

            mensaje.To.Add(destinatario);

            using var cliente = new SmtpClient(_opciones.Host, _opciones.Port)
            {
                EnableSsl = _opciones.UsarSsl
            };

            if (!string.IsNullOrWhiteSpace(_opciones.Usuario))
            {
                cliente.Credentials = new NetworkCredential(_opciones.Usuario, _opciones.Password);
            }

            await cliente.SendMailAsync(mensaje, cancellationToken);
            _logger.LogInformation("Correo enviado a {Destinatario}: {Asunto}", destinatario, asunto);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "No se pudo enviar el correo a {Destinatario}.", destinatario);
            throw new InvalidOperationException("No se pudo enviar el correo electrónico.", ex);
        }
    }

    private async Task GuardarEnCarpetaLocalAsync(
        string destinatario,
        string asunto,
        string cuerpoHtml,
        CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_carpetaLocal);

        var nombre = string.Create(
            CultureInfo.InvariantCulture,
            $"{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.eml");

        var ruta = Path.Combine(_carpetaLocal, nombre);
        var contenido = new StringBuilder()
            .Append("From: ").Append(_opciones.Remitente).AppendLine()
            .Append("To: ").Append(destinatario).AppendLine()
            .Append("Subject: ").Append(asunto).AppendLine()
            .Append("Date: ").Append(DateTime.UtcNow.ToString("R", CultureInfo.InvariantCulture)).AppendLine()
            .Append("Content-Type: text/html; charset=utf-8").AppendLine()
            .AppendLine()
            .AppendLine(cuerpoHtml)
            .ToString();

        await File.WriteAllTextAsync(ruta, contenido, Encoding.UTF8, cancellationToken);

        _logger.LogWarning(
            "Proveedor de correo Archivo. El correo para {Destinatario} se guardó en {Ruta}.",
            destinatario,
            ruta);
    }
}
