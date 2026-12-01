using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Activos;
using AssetManager.Application.Dtos.Depreciacion;
using AssetManager.Application.Handlers.Activos;
using AssetManager.Application.Interfaces;
using AssetManager.Infrastructure.Handlers;
using Moq;

namespace AssetManager.UnitTests;

public sealed class DetalleActivoHandlerTests
{
    private readonly Mock<IActivoService> _activos = new();
    private readonly Mock<IDepreciacionService> _depreciaciones = new();
    private readonly DetalleActivoHandler _handler;

    public DetalleActivoHandlerTests()
    {
        _handler = new DetalleActivoHandler(_activos.Object, _depreciaciones.Object);
    }

    [Fact]
    public async Task Detalle_existente_devuelve_el_resumen_y_el_historial()
    {
        var activo = new ActivoFormDto
        {
            Codigo = "371",
            DescripcionEquipo = "Monitor de signos vitales"
        };

        var historial = new PagedResult<DepreciacionListadoDto>(
            [new DepreciacionListadoDto { Id = 1, CodigoActivo = "371" }],
            Page: 1,
            PageSize: 10,
            TotalCount: 1);

        _activos.Setup(s => s.ObtenerAsync("371", It.IsAny<CancellationToken>()))
            .ReturnsAsync(activo);
        _depreciaciones
            .Setup(s => s.BuscarHistorialAsync("371", 2, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(historial);

        var resultado = await _handler.HandleAsync(new DetalleActivoQuery("371", 2));

        Assert.NotNull(resultado);
        Assert.Same(activo, resultado.Activo);
        Assert.Same(historial, resultado.Historial);

        _activos.Verify(s => s.ObtenerAsync("371", It.IsAny<CancellationToken>()), Times.Once);
        _depreciaciones.Verify(
            s => s.BuscarHistorialAsync("371", 2, 10, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Detalle_inexistente_devuelve_null_y_no_consulta_el_historial()
    {
        _activos.Setup(s => s.ObtenerAsync("999", It.IsAny<CancellationToken>()))
            .ReturnsAsync((ActivoFormDto?)null);

        var resultado = await _handler.HandleAsync(new DetalleActivoQuery("999", 1));

        Assert.Null(resultado);

        _depreciaciones.Verify(
            s => s.BuscarHistorialAsync(
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
