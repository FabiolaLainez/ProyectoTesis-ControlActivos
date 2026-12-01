using AssetManager.Application.Common;

namespace AssetManager.UnitTests;

public sealed class NumeroNormalizadorTests
{
    [Theory]
    [InlineData("10,000", 10000)]
    [InlineData("10.000", 10000)]
    [InlineData("10000", 10000)]
    [InlineData("10,000.50", 10000.5)]
    [InlineData("10.000,50", 10000.5)]
    [InlineData("10.5", 10.5)]
    [InlineData("10,5", 10.5)]
    [InlineData("1.234.567,89", 1234567.89)]
    [InlineData("1,234,567.89", 1234567.89)]
    public void Interpreta_los_dos_formatos_habituales(string texto, double esperado)
    {
        Assert.True(NumeroNormalizador.TryParse(texto, out var valor));
        Assert.Equal((decimal)esperado, valor);
    }

    [Theory]
    [InlineData((string?)null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("10,000,abc")]
    public void Rechaza_textos_sin_numero(string? texto)
    {
        Assert.False(NumeroNormalizador.TryParse(texto, out _));
    }
}
