using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Cuenta;
using AssetManager.Application.Validators;
using Microsoft.Extensions.Options;

namespace AssetManager.UnitTests;

public sealed class PasswordValidatorTests
{
    private static readonly IOptions<OpcionesDominiosCorreo> DominiosPermitidos =
        Options.Create(new OpcionesDominiosCorreo());

    private readonly PrimerAccesoValidator _validador = new(DominiosPermitidos);

    [Theory]
    [InlineData("Corta1!", PoliticaPassword.MensajeLongitud)]
    [InlineData("sinmayuscula1!", PoliticaPassword.MensajeMayuscula)]
    [InlineData("SINMINUSCULA1!", PoliticaPassword.MensajeMinuscula)]
    [InlineData("SinDigitos!", PoliticaPassword.MensajeDigito)]
    [InlineData("SinSimbolo1", PoliticaPassword.MensajeCaracterEspecial)]
    public async Task Password_invalida_devuelve_el_mensaje_correspondiente(
        string password,
        string mensajeEsperado)
    {
        var resultado = await _validador.ValidateAsync(CrearDto(password));

        Assert.False(resultado.IsValid);
        Assert.Contains(resultado.Errors, error => error.ErrorMessage == mensajeEsperado);
    }

    [Fact]
    public async Task Password_que_cumple_la_politica_es_valida()
    {
        var resultado = await _validador.ValidateAsync(CrearDto("Valida1!"));

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public async Task Confirmacion_distinta_es_rechazada()
    {
        var dto = CrearDto("Valida1!");
        dto.ConfirmarPassword = "OtraClave1!";

        var resultado = await _validador.ValidateAsync(dto);

        Assert.False(resultado.IsValid);
        Assert.Contains(
            resultado.Errors,
            error => error.ErrorMessage.Contains("no coincide", StringComparison.OrdinalIgnoreCase));
    }

    private static PrimerAccesoDto CrearDto(string password) => new()
    {
        Email = "usuario.prueba@hospitalbendana.com",
        Password = password,
        ConfirmarPassword = password
    };
}
