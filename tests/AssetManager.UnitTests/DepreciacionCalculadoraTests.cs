using AssetManager.Application.Calculos;

namespace AssetManager.UnitTests;

public sealed class DepreciacionCalculadoraTests
{
    [Fact]
    public void El_residual_es_el_porcentaje_del_costo()
    {
        // 10% de 10,000 = 1,000.
        var resultado = DepreciacionCalculadora.CalcularValorResidual(10000m, 10m);

        Assert.Equal(1000.00m, resultado!.Value);
    }

    [Fact]
    public void El_residual_sin_porcentaje_es_cero()
    {
        var resultado = DepreciacionCalculadora.CalcularValorResidual(10000m, 0m);

        Assert.Equal(0.00m, resultado!.Value);
    }

    [Fact]
    public void El_residual_redondea_a_dos_decimales()
    {
        // 15% de 333.37 = 50.0055 → 50.01.
        var resultado = DepreciacionCalculadora.CalcularValorResidual(333.37m, 15m);

        Assert.Equal(50.01m, resultado!.Value);
    }

    [Fact]
    public void Sin_valor_de_adquisicion_no_calcula_el_residual()
    {
        Assert.Null(DepreciacionCalculadora.CalcularValorResidual(null, 10m));
    }

    [Fact]
    public void La_depreciacion_anual_resta_el_valor_residual()
    {
        // (10,000 − 4,000) ÷ 5 años = 1,200 al año.
        var resultado = DepreciacionCalculadora.CalcularDepreciacionAnual(10000m, 4000m, 5);

        Assert.Equal(1200.00m, resultado!.Value);
    }

    [Fact]
    public void Sin_residual_la_anual_es_el_costo_dividido_en_los_anios()
    {
        var resultado = DepreciacionCalculadora.CalcularDepreciacionAnual(10000m, null, 5);

        Assert.Equal(2000.00m, resultado!.Value);
    }

    [Fact]
    public void La_anual_redondea_a_dos_decimales()
    {
        // 1,000 ÷ 3 años = 333.333… → 333.33.
        var resultado = DepreciacionCalculadora.CalcularDepreciacionAnual(1000m, 0m, 3);

        Assert.Equal(333.33m, resultado!.Value);
    }

    [Fact]
    public void Sin_valor_de_adquisicion_no_calcula_depreciacion()
    {
        var resultado = DepreciacionCalculadora.CalcularDepreciacionAnual(null, 0m, 5);

        Assert.Null(resultado);
    }

    [Fact]
    public void Sin_vida_util_no_calcula_depreciacion()
    {
        var resultado = DepreciacionCalculadora.CalcularDepreciacionAnual(28500m, 0m, null);

        Assert.Null(resultado);
    }

    [Fact]
    public void Vida_util_en_cero_no_calcula_depreciacion()
    {
        var resultado = DepreciacionCalculadora.CalcularDepreciacionAnual(28500m, 0m, 0);

        Assert.Null(resultado);
    }

    [Fact]
    public void Residual_igual_al_costo_no_deja_nada_por_depreciar()
    {
        Assert.Null(DepreciacionCalculadora.CalcularDepreciacionAnual(10000m, 10000m, 5));
    }

    [Fact]
    public void Vida_util_exacta_de_cinco_anios()
    {
        var resultado = DepreciacionCalculadora.CalcularAniosVidaUtil(
            new DateTime(2024, 3, 15),
            new DateTime(2029, 3, 15));

        Assert.Equal(5, resultado);
    }

    [Fact]
    public void Vida_util_incompleta_redondea_hacia_abajo()
    {
        var resultado = DepreciacionCalculadora.CalcularAniosVidaUtil(
            new DateTime(2024, 3, 15),
            new DateTime(2026, 12, 31));

        Assert.Equal(2, resultado);
    }

    [Fact]
    public void Aniversario_del_29_de_febrero_todavia_no_cuenta()
    {
        var resultado = DepreciacionCalculadora.CalcularAniosVidaUtil(
            new DateTime(2024, 2, 29),
            new DateTime(2025, 2, 27));

        Assert.Equal(0, resultado);
    }

    [Theory]
    [InlineData(2025, 3, 15)]
    [InlineData(2024, 1, 10)]
    public void Sin_periodo_positivo_la_vida_util_es_cero(int anio, int mes, int dia)
    {
        var resultado = DepreciacionCalculadora.CalcularAniosVidaUtil(
            new DateTime(2025, 3, 15),
            new DateTime(anio, mes, dia));

        Assert.Equal(0, resultado);
    }

    [Fact]
    public void Sin_fecha_de_inicio_no_calcula_vida_util()
    {
        var resultado = DepreciacionCalculadora.CalcularAniosVidaUtil(
            null,
            new DateTime(2029, 3, 15));

        Assert.Null(resultado);
    }

    [Fact]
    public void Sin_fecha_final_no_calcula_vida_util()
    {
        var resultado = DepreciacionCalculadora.CalcularAniosVidaUtil(
            new DateTime(2024, 3, 15),
            null);

        Assert.Null(resultado);
    }
}
