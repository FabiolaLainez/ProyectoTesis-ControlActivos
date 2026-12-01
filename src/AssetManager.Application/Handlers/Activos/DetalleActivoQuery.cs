namespace AssetManager.Application.Handlers.Activos;

/// <summary>
/// Consulta del detalle de un activo: su resumen y el historial paginado de
/// depreciación. Devuelve <c>null</c> cuando el código no existe.
/// </summary>
public sealed record DetalleActivoQuery(
    string Codigo,
    int Page,
    int PageSize = 10);
