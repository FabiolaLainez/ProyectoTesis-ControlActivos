using AssetManager.Application.Dtos.Notificacion;
using AssetManager.Application.Validators;

namespace AssetManager.UnitTests;

public sealed class NotificacionConfiguracionDtoValidatorTests
{
    private readonly NotificacionConfiguracionDtoValidator _validador = new();

    [Fact]
    public async Task Anios_de_vida_util_fuera_de_rango_son_rechazados()
    {
        var dto = new NotificacionConfiguracionDto { AniosVidaUtil = 0 };

        var resultado = await _validador.ValidateAsync(dto);

        Assert.False(resultado.IsValid);
        Assert.Contains(
            resultado.Errors,
            error => error.ErrorMessage.Contains("años de vida útil", StringComparison.OrdinalIgnoreCase));

        dto.AniosVidaUtil = 101;
        resultado = await _validador.ValidateAsync(dto);

        Assert.False(resultado.IsValid);
    }

    [Fact]
    public async Task Lista_de_correos_de_notificacion_valida_es_aceptada()
    {
        var dto = new NotificacionConfiguracionDto
        {
            AniosVidaUtil = 5,
            EmailsNotificacionBajas =
                "jefe@hospitalbendana.com; af@hospitalbendana.com, otro@hospitalbendana.com"
        };

        var resultado = await _validador.ValidateAsync(dto);

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public async Task Lista_de_correos_con_direcciones_invalidas_es_rechazada()
    {
        var dto = new NotificacionConfiguracionDto
        {
            AniosVidaUtil = 5,
            EmailsNotificacionBajas = "jefe@hospitalbendana.com; no-es-un-correo"
        };

        var resultado = await _validador.ValidateAsync(dto);

        Assert.False(resultado.IsValid);
        Assert.Contains(
            resultado.Errors,
            error => error.ErrorMessage.Contains("jefes de área", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Lista_de_correos_vacia_es_aceptada()
    {
        var dto = new NotificacionConfiguracionDto
        {
            AniosVidaUtil = 5,
            EmailsNotificacionBajas = "  "
        };

        var resultado = await _validador.ValidateAsync(dto);

        Assert.True(resultado.IsValid);
    }
}
