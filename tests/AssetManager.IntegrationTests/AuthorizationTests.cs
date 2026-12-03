using System.Net;
using AssetManager.Domain.Security;
using AssetManager.IntegrationTests.Infrastructure;

namespace AssetManager.IntegrationTests;

public sealed class AuthorizationTests : IntegrationTestBase
{
    [Fact]
    public async Task Endpoint_protegido_sin_autenticar_redirige_al_login()
    {
        var respuesta = await Client.GetAsync("/Usuarios");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        Assert.Contains(
            "/Account/Login",
            respuesta.Headers.Location?.OriginalString ?? string.Empty,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Usuario_con_permiso_puede_acceder_al_modulo()
    {
        var usuario = await CrearUsuarioAsync(
            "consulta@hospitalbendana.com",
            "Clave123!",
            debeCambiarPassword: false,
            RolesSistema.Consulta);

        await IniciarSesionAsync(usuario.Email!, "Clave123!");

        var respuesta = await Client.GetAsync("/Usuarios");
        var html = await respuesta.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("Usuarios", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Usuario_sin_permiso_recibe_la_pagina_de_acceso_denegado()
    {
        await CrearRolAsync("SoloInicio");

        var usuario = await CrearUsuarioAsync(
            "sinpermiso@hospitalbendana.com",
            "Clave123!",
            debeCambiarPassword: false,
            "SoloInicio");

        await IniciarSesionAsync(usuario.Email!, "Clave123!");

        var respuesta = await Client.GetAsync("/Usuarios");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        Assert.Contains(
            "/Account/AccesoDenegado",
            respuesta.Headers.Location?.OriginalString ?? string.Empty,
            StringComparison.OrdinalIgnoreCase);

        var destino = respuesta.Headers.Location?.PathAndQuery
            ?? throw new InvalidOperationException("La respuesta de acceso denegado no incluye un destino.");

        var paginaDenegada = await Client.GetAsync(destino);
        var html = await paginaDenegada.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, paginaDenegada.StatusCode);
        Assert.Contains("Acceso denegado", html, StringComparison.OrdinalIgnoreCase);
    }
}
