using System.Net;
using AssetManager.Domain.Security;
using AssetManager.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace AssetManager.IntegrationTests;

public sealed class RecuperarPasswordIntegrationTests : IntegrationTestBase
{
    [Fact]
    public async Task Envía_enlace_de_recuperación_a_la_cuenta_activa()
    {
        var usuario = await CrearUsuarioAsync(
            "usuario@hospitalbendana.com",
            "Clave123!",
            debeCambiarPassword: false,
            RolesSistema.Consulta);

        var respuesta = await PostFormAsync(
            "/Account/RecuperarPassword",
            new Dictionary<string, string?>
            {
                ["Email"] = usuario.Email
            },
            "/Account/RecuperarPassword");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

        var html = await respuesta.Content.ReadAsStringAsync();
        Assert.Contains("enviamos un enlace de recuperación", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("entorno on-premise", html);

        var enlace = Factory.Correo.ObtenerUltimoEnlace(usuario.Email!);
        Assert.NotNull(enlace);
        Assert.Contains("/Account/ResetPassword", enlace, StringComparison.OrdinalIgnoreCase);

        var mensaje = Assert.Single(Factory.Correo.Mensajes);
        Assert.Equal("Recuperación de contraseña", mensaje.Asunto);
        Assert.Equal(usuario.Email, mensaje.Destinatario);
    }

    [Fact]
    public async Task No_envia_correo_cuando_el_correo_no_existe()
    {
        var respuesta = await PostFormAsync(
            "/Account/RecuperarPassword",
            new Dictionary<string, string?>
            {
                ["Email"] = "noexiste@hospitalbendana.com"
            },
            "/Account/RecuperarPassword");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

        var html = await respuesta.Content.ReadAsStringAsync();
        Assert.Contains("enviamos un enlace de recuperación", html, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(Factory.Correo.Mensajes);
    }

    [Fact]
    public async Task No_envia_correo_a_cuentas_inactivas()
    {
        var usuario = await CrearUsuarioAsync(
            "inactiva@hospitalbendana.com",
            "Clave123!",
            debeCambiarPassword: false,
            RolesSistema.Consulta);

        await ConsultarDbAsync(async dbContext =>
        {
            await dbContext.Users
                .Where(actual => actual.Id == usuario.Id)
                .ExecuteUpdateAsync(actualizacion => actualizacion
                    .SetProperty(actual => actual.Activo, false));

            return true;
        });

        var respuesta = await PostFormAsync(
            "/Account/RecuperarPassword",
            new Dictionary<string, string?>
            {
                ["Email"] = usuario.Email
            },
            "/Account/RecuperarPassword");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Empty(Factory.Correo.Mensajes);
    }

    [Fact]
    public async Task Permite_restablecer_la_contraseña_con_el_enlace_enviado()
    {
        var usuario = await CrearUsuarioAsync(
            "flainez@hospitalbendana.com",
            "Clave123!",
            debeCambiarPassword: false,
            RolesSistema.Consulta);

        var solicitud = await PostFormAsync(
            "/Account/RecuperarPassword",
            new Dictionary<string, string?>
            {
                ["Email"] = usuario.Email
            },
            "/Account/RecuperarPassword");

        Assert.Equal(HttpStatusCode.OK, solicitud.StatusCode);

        var enlace = Factory.Correo.ObtenerUltimoEnlace(usuario.Email!);
        Assert.NotNull(enlace);

        var uri = new Uri(enlace!);
        var ruta = uri.PathAndQuery;

        var vista = await Client.GetAsync(ruta);
        Assert.Equal(HttpStatusCode.OK, vista.StatusCode);

        var nuevaPassword = "NuevaClave123!";

        var restablecer = await PostFormAsync(
            ruta,
            new Dictionary<string, string?>
            {
                ["Email"] = usuario.Email,
                ["Token"] = ExtraerParametro(uri, "token"),
                ["Password"] = nuevaPassword,
                ["ConfirmarPassword"] = nuevaPassword
            },
            ruta);

        Assert.Equal(HttpStatusCode.Redirect, restablecer.StatusCode);
        Assert.Contains(
            "/Account/Login",
            restablecer.Headers.Location?.OriginalString ?? string.Empty,
            StringComparison.OrdinalIgnoreCase);

        var login = await IniciarSesionAsync(usuario.Email!, nuevaPassword);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
    }

    private static string ExtraerParametro(Uri uri, string nombre)
    {
        var consulta = uri.Query.TrimStart('?');

        foreach (var parametro in consulta.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var partes = parametro.Split('=', 2);

            if (partes.Length == 2
                && string.Equals(Uri.UnescapeDataString(partes[0]), nombre, StringComparison.OrdinalIgnoreCase))
            {
                return Uri.UnescapeDataString(partes[1]);
            }
        }

        throw new InvalidOperationException($"El parámetro '{nombre}' no está en el enlace: {uri}");
    }
}
