using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Activos;
using AssetManager.Application.Handlers.Activos;
using AssetManager.Application.Interfaces;

namespace AssetManager.Infrastructure.Handlers;

/// <summary>
/// Obtiene el detalle de un activo: su resumen y el historial paginado de
/// depreciación. La lógica de presentación (no encontrado, permisos, vistas)
/// permanece en la capa Web.
/// </summary>
public sealed class DetalleActivoHandler
    : IQueryHandler<DetalleActivoQuery, DetalleActivoDto?>
{
    private readonly IActivoService _activos;
    private readonly IDepreciacionService _depreciaciones;

    public DetalleActivoHandler(
        IActivoService activos,
        IDepreciacionService depreciaciones)
    {
        _activos = activos;
        _depreciaciones = depreciaciones;
    }

    public async Task<DetalleActivoDto?> HandleAsync(
        DetalleActivoQuery query,
        CancellationToken cancellationToken = default)
    {
        var activo = await _activos.ObtenerAsync(query.Codigo, cancellationToken);

        if (activo is null)
        {
            return null;
        }

        var historial = await _depreciaciones.BuscarHistorialAsync(
            activo.Codigo,
            query.Page,
            query.PageSize,
            cancellationToken);

        var imagenes = await _activos.ObtenerImagenesAsync(activo.Codigo, cancellationToken);

        return new DetalleActivoDto
        {
            Activo = activo,
            Imagenes = imagenes,
            Historial = historial
        };
    }
}
