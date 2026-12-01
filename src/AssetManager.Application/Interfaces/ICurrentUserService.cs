namespace AssetManager.Application.Interfaces;

/// <summary>Datos del usuario autenticado en la petición actual.</summary>
public interface ICurrentUserService
{
    string? UsuarioId { get; }

    string? Nombre { get; }

    string? Ip { get; }

    bool EstaAutenticado { get; }
}
