using System.Text.RegularExpressions;
using AssetManager.Application.Interfaces;

namespace AssetManager.IntegrationTests.Infrastructure;

/// <summary>Captura los correos enviados durante una prueba para poder validar el código.</summary>
public sealed class CorreoCapturado : IEmailSender
{
    private readonly List<CorreoEnviado> _mensajes = [];
    private readonly object _candado = new();

    public IReadOnlyList<CorreoEnviado> Mensajes
    {
        get
        {
            lock (_candado)
            {
                return _mensajes.ToList();
            }
        }
    }

    public Task EnviarAsync(
        string destinatario,
        string asunto,
        string cuerpoHtml,
        CancellationToken cancellationToken = default)
    {
        lock (_candado)
        {
            _mensajes.Add(new CorreoEnviado(destinatario, asunto, cuerpoHtml));
        }

        return Task.CompletedTask;
    }

    public string? ObtenerUltimoCodigo(string destinatario)
    {
        lock (_candado)
        {
            var mensaje = _mensajes.LastOrDefault(correo =>
                string.Equals(correo.Destinatario, destinatario, StringComparison.OrdinalIgnoreCase));

            if (mensaje is null)
            {
                return null;
            }

            var coincidencia = Regex.Match(mensaje.CuerpoHtml, @">(\d{6})<");
            return coincidencia.Success ? coincidencia.Groups[1].Value : null;
        }
    }

    /// <summary>Devuelve el primer enlace href del último correo enviado al destinatario.</summary>
    public string? ObtenerUltimoEnlace(string destinatario)
    {
        lock (_candado)
        {
            var mensaje = _mensajes.LastOrDefault(correo =>
                string.Equals(correo.Destinatario, destinatario, StringComparison.OrdinalIgnoreCase));

            if (mensaje is null)
            {
                return null;
            }

            var coincidencia = Regex.Match(mensaje.CuerpoHtml, "href=\"([^\"]+)\"", RegexOptions.IgnoreCase);
            return coincidencia.Success
                ? System.Net.WebUtility.HtmlDecode(coincidencia.Groups[1].Value)
                : null;
        }
    }
}

public sealed record CorreoEnviado(string Destinatario, string Asunto, string CuerpoHtml);
