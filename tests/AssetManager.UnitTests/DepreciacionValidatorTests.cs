using AssetManager.Application.Calculos;
using AssetManager.Application.Dtos.Depreciacion;
using AssetManager.Application.Validators;

namespace AssetManager.UnitTests;

public sealed class DepreciacionValidatorTests
{
    private readonly DepreciacionValidator _validador = new();

    [Fact]
    public void Depreciacion_valida_es_aceptada()
    {
        var resultado = _validador.Validate(CrearValida());

        Assert.True(resultado.IsValid);
    }

    [Theory]
    [InlineData(nameof(DepreciacionFormDto.CodigoActivo))]
    [InlineData(nameof(DepreciacionFormDto.ValorAdquisicion))]
    [InlineData(nameof(DepreciacionFormDto.FechaInicioDepreciacion))]
    [InlineData(nameof(DepreciacionFormDto.AniosVidaUtil))]
    [InlineData(nameof(DepreciacionFormDto.MetodoDepreciacion))]
    public void Campos_obligatorios_son_rechazados(string propiedad)
    {
        var depreciacion = CrearValida();
        VaciarPropiedad(depreciacion, propiedad);

        var resultado = _validador.Validate(depreciacion);

        Assert.False(resultado.IsValid);
        Assert.Contains(resultado.Errors, error => error.PropertyName == propiedad);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(101.0)]
    public void Tasa_fuera_de_rango_es_rechazada(double tasa)
    {
        var depreciacion = CrearValida();
        depreciacion.TasaDepreciacion = (decimal)tasa;

        var resultado = _validador.Validate(depreciacion);

        Assert.False(resultado.IsValid);
        Assert.Contains(
            resultado.Errors,
            error => error.PropertyName == nameof(DepreciacionFormDto.TasaDepreciacion));
    }

    [Theory]
    [InlineData(0.01)]
    [InlineData(100.0)]
    public void Tasa_en_los_limites_es_aceptada(double tasa)
    {
        var depreciacion = CrearValida();
        depreciacion.TasaDepreciacion = (decimal)tasa;

        var resultado = _validador.Validate(depreciacion);

        Assert.True(resultado.IsValid);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Porcentaje_residual_fuera_de_rango_es_rechazado(double porcentaje)
    {
        var depreciacion = CrearValida();
        depreciacion.PorcentajeResidual = (decimal)porcentaje;

        var resultado = _validador.Validate(depreciacion);

        Assert.False(resultado.IsValid);
        Assert.Contains(
            resultado.Errors,
            error => error.PropertyName == nameof(DepreciacionFormDto.PorcentajeResidual));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    public void Porcentaje_residual_en_los_limites_es_aceptado(double porcentaje)
    {
        var depreciacion = CrearValida();
        depreciacion.PorcentajeResidual = (decimal)porcentaje;

        var resultado = _validador.Validate(depreciacion);

        Assert.True(resultado.IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void Anios_fuera_de_rango_son_rechazados(int anios)
    {
        var depreciacion = CrearValida();
        depreciacion.AniosVidaUtil = anios;

        var resultado = _validador.Validate(depreciacion);

        Assert.False(resultado.IsValid);
        Assert.Contains(
            resultado.Errors,
            error => error.PropertyName == nameof(DepreciacionFormDto.AniosVidaUtil));
    }

    [Fact]
    public void Metodo_distinto_a_linea_recta_es_rechazado()
    {
        var depreciacion = CrearValida();
        depreciacion.MetodoDepreciacion = "Saldo decreciente";

        var resultado = _validador.Validate(depreciacion);

        Assert.False(resultado.IsValid);
        Assert.Contains(
            resultado.Errors,
            error => error.PropertyName == nameof(DepreciacionFormDto.MetodoDepreciacion));
    }

    [Fact]
    public void Valor_de_adquisicion_negativo_es_rechazado()
    {
        var depreciacion = CrearValida();
        depreciacion.ValorAdquisicion = -0.01m;

        var resultado = _validador.Validate(depreciacion);

        Assert.False(resultado.IsValid);
        Assert.Contains(
            resultado.Errors,
            error => error.PropertyName == nameof(DepreciacionFormDto.ValorAdquisicion));
    }

    [Fact]
    public void Numero_de_compra_de_mas_de_50_caracteres_es_rechazado()
    {
        var depreciacion = CrearValida();
        depreciacion.NumeroCompra = new string('A', 51);

        var resultado = _validador.Validate(depreciacion);

        Assert.False(resultado.IsValid);
        Assert.Contains(
            resultado.Errors,
            error => error.PropertyName == nameof(DepreciacionFormDto.NumeroCompra));
    }

    [Fact]
    public void Proveedor_de_mas_de_150_caracteres_es_rechazado()
    {
        var depreciacion = CrearValida();
        depreciacion.NombreProveedor = new string('A', 151);

        var resultado = _validador.Validate(depreciacion);

        Assert.False(resultado.IsValid);
        Assert.Contains(
            resultado.Errors,
            error => error.PropertyName == nameof(DepreciacionFormDto.NombreProveedor));
    }

    private static DepreciacionFormDto CrearValida() => new()
    {
        CodigoActivo = "371",
        DescripcionActivo = "Monitor de signos vitales",
        FechaAdquisicion = new DateTime(2024, 3, 15),
        ValorAdquisicion = 28500.00m,
        FechaInicioDepreciacion = new DateTime(2024, 3, 15),
        FechaFinalDepreciacion = new DateTime(2029, 3, 15),
        TasaDepreciacion = 1m,
        AniosVidaUtil = 5,
        ValorDepreciacionAnual = 5130.00m,
        NumeroCompra = "FAC-2024-001",
        NombreProveedor = "Distribuidora Médica Central",
        MetodoDepreciacion = DepreciacionCalculadora.MetodoLineaRecta
    };

    private static void VaciarPropiedad(DepreciacionFormDto depreciacion, string propiedad)
    {
        var informacion = typeof(DepreciacionFormDto).GetProperty(propiedad)
            ?? throw new InvalidOperationException($"No existe la propiedad '{propiedad}'.");

        informacion.SetValue(
            depreciacion,
            informacion.PropertyType == typeof(string) ? string.Empty : null);
    }
}
