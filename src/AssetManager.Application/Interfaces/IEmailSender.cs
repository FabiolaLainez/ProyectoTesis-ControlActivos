namespace AssetManager.Application.Interfaces;

/// <summary>Envía mensajes de correo electrónico a los usuarios del sistema.</summary>
public interface IEmailSender
{
    Task EnviarAsync(
        string destinatario,
        string asunto,
        string cuerpoHtml,
        CancellationToken cancellationToken = default);
}
