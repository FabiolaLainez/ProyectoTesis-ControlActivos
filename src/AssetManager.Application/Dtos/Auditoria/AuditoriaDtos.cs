namespace AssetManager.Application.Dtos.Auditoria;

public sealed class AuditoriaFiltro
{
    public string? Usuario { get; set; }

    public string? Entidad { get; set; }

    public string? Accion { get; set; }

    public DateTime? Desde { get; set; }

    public DateTime? Hasta { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 20;
}

public sealed class AuditoriaListadoDto
{
    public long Id { get; set; }

    public string? UsuarioId { get; set; }

    public string UsuarioNombre { get; set; } = string.Empty;

    public string Accion { get; set; } = string.Empty;

    public string Entidad { get; set; } = string.Empty;

    public string? EntidadId { get; set; }

    public DateTime Fecha { get; set; }

    public string Ip { get; set; } = string.Empty;

    public string? Notas { get; set; }

    public string? DatosAntes { get; set; }

    public string? DatosDespues { get; set; }

    public string? DatosAntesLegible { get; set; }

    public string? DatosDespuesLegible { get; set; }
}

public sealed class AuditoriaOpcionesFiltroDto
{
    public IReadOnlyList<string> Usuarios { get; set; } = [];

    public IReadOnlyList<string> Entidades { get; set; } = [];

    public IReadOnlyList<string> Acciones { get; set; } = [];
}

public sealed record RegistroAuditoria(
    string Accion,
    string Entidad,
    string? EntidadId = null,
    string? DatosAntes = null,
    string? DatosDespues = null,
    string? Notas = null,
    string? UsuarioId = null,
    string? UsuarioNombre = null);
