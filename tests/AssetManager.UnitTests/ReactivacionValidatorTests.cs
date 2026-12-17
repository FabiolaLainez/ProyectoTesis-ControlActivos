using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Cuenta;
using AssetManager.Application.Validators;
using Microsoft.Extensions.Options;

namespace AssetManager.UnitTests;

public sealed class ReactivacionValidatorTests
{
    private static readonly IOptions<OpcionesDominiosCorreo> DominiosPermitidos =
        Options.Create(new OpcionesDominiosCorreo());

    [Theory]
    [InlineData("123456", true)]
    [InlineData("000000", true)]
    [InlineData("12345", false)]
    [InlineData("1234567", false)]
    [InlineData("12345a", false)]
    [InlineData("", false)]
    public void Codigo_de_reactivacion_debe_tener_seis_digitos(string codigo, bool valido)
    {
        var validador = new ReactivarCuentaValidator(DominiosPermitidos);

        var resultado = validador.Validate(new ReactivarCuentaDto
        {
            Email = "usuario@hospitalbendana.com",
            Codigo = codigo
        });

        Assert.Equal(valido, resultado.IsValid);
    }

    [Theory]
    [InlineData("usuario@hospitalbendana.com", true)]
    [InlineData("sin-arroba", false)]
    [InlineData("", false)]
    public void Solicitud_de_reactivacion_valida_el_correo(string email, bool valido)
    {
        var validador = new SolicitarReactivacionValidator(DominiosPermitidos);

        var resultado = validador.Validate(new SolicitarReactivacionDto { Email = email });

        Assert.Equal(valido, resultado.IsValid);
    }
}
