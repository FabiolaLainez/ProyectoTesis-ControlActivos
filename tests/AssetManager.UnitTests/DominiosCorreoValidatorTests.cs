using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Cuenta;
using AssetManager.Application.Dtos.Usuarios;
using AssetManager.Application.Validators;
using Microsoft.Extensions.Options;

namespace AssetManager.UnitTests;

public sealed class DominiosCorreoValidatorTests
{
    private static readonly IOptions<OpcionesDominiosCorreo> DominiosPermitidos =
        Options.Create(new OpcionesDominiosCorreo());

    [Theory]
    [InlineData("usuario@hospitalbendana.com")]
    [InlineData("usuario@gmail.com")]
    [InlineData("usuario@outlook.com")]
    [InlineData("USUARIO@OUTLOOK.COM")]
    public async Task Login_acepta_los_dominios_de_la_lista_blanca(string email)
    {
        var resultado = await new LoginValidator(DominiosPermitidos)
            .ValidateAsync(new LoginDto { Email = email, Password = "Clave123!" });

        Assert.True(resultado.IsValid);
    }

    [Theory]
    [InlineData("usuario@yahoo.com")]
    [InlineData("usuario@correo.uy")]
    public async Task Login_rechaza_dominios_fuera_de_la_lista_blanca(string email)
    {
        var resultado = await new LoginValidator(DominiosPermitidos)
            .ValidateAsync(new LoginDto { Email = email, Password = "Clave123!" });

        Assert.False(resultado.IsValid);
        Assert.Contains(resultado.Errors, error =>
            error.ErrorMessage.Contains("hospitalbendana.com", StringComparison.OrdinalIgnoreCase)
            && error.ErrorMessage.Contains("gmail.com", StringComparison.OrdinalIgnoreCase)
            && error.ErrorMessage.Contains("outlook.com", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Login_sin_arroba_no_muestra_el_mensaje_de_dominios()
    {
        var resultado = await new LoginValidator(DominiosPermitidos)
            .ValidateAsync(new LoginDto { Email = "sin-arroba", Password = "Clave123!" });

        Assert.False(resultado.IsValid);
        Assert.DoesNotContain(resultado.Errors, error =>
            error.ErrorMessage.Contains("Dominios aceptados", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Configuracion_vacia_usa_los_dominios_predeterminados()
    {
        var opciones = Options.Create(new OpcionesDominiosCorreo { Dominios = "   " });

        var resultado = await new LoginValidator(opciones)
            .ValidateAsync(new LoginDto { Email = "alguien@gmail.com", Password = "Clave123!" });

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public async Task Configuracion_personalizada_reemplaza_la_lista_predeterminada()
    {
        var opciones = Options.Create(new OpcionesDominiosCorreo { Dominios = "hospitalbendana.com" });

        var conGmail = await new LoginValidator(opciones)
            .ValidateAsync(new LoginDto { Email = "alguien@gmail.com", Password = "Clave123!" });

        var institucional = await new LoginValidator(opciones)
            .ValidateAsync(new LoginDto { Email = "alguien@hospitalbendana.com", Password = "Clave123!" });

        Assert.False(conGmail.IsValid);
        Assert.True(institucional.IsValid);
    }

    [Fact]
    public async Task Crear_usuario_valida_el_dominio_del_correo()
    {
        var validador = new UsuarioCrearValidator(DominiosPermitidos);

        var resultado = await validador.ValidateAsync(new UsuarioCrearDto
        {
            NombreCompleto = "Usuario de prueba",
            Email = "usuario@yahoo.com",
            Rol = "Consulta"
        });

        Assert.False(resultado.IsValid);
        Assert.Contains(resultado.Errors, error =>
            error.ErrorMessage.Contains("Dominios aceptados", StringComparison.OrdinalIgnoreCase));
    }
}
