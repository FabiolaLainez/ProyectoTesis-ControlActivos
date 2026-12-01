namespace AssetManager.Domain.Entities;

public static class AccionesAuditoria
{
    public const string Crear = "Crear";
    public const string Editar = "Editar";
    public const string Eliminar = "Eliminar";
    public const string Login = "Login";
    public const string Logout = "Logout";
    public const string LoginFallido = "LoginFallido";

    public static readonly IReadOnlyList<string> Todas =
    [
        Crear, Editar, Eliminar, Login, Logout, LoginFallido
    ];
}

public sealed class AuditoriaLog
{
    public long Id { get; set; }

    public string? UsuarioId { get; set; }

    /// <summary>Nombre del usuario al momento del evento (snapshot).</summary>
    public string UsuarioNombre { get; set; } = string.Empty;

    public string Accion { get; set; } = string.Empty;

    public string Entidad { get; set; } = string.Empty;

    public string? EntidadId { get; set; }

    /// <summary>Estado previo serializado como JSON.</summary>
    public string? DatosAntes { get; set; }

    /// <summary>Estado posterior serializado como JSON.</summary>
    public string? DatosDespues { get; set; }

    public DateTime Fecha { get; set; } = DateTime.UtcNow;

    public string Ip { get; set; } = string.Empty;

    public string? Notas { get; set; }
}
