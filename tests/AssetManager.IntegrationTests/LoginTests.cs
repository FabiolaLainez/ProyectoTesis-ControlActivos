using System.Net;
using AssetManager.Domain.Entities;
using AssetManager.Infrastructure.Data;
using AssetManager.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace AssetManager.IntegrationTests;

public sealed class LoginTests : IntegrationTestBase
{
    private const string EmailAdministrador = "admin@hospitalbendana.com";
    private const string PasswordAdministrador = DbSeeder.PasswordAdministradorPredeterminada;

    [Fact]
    public async Task Login_exitoso_exige_cambiar_la_password_temporal()
    {
        var administrador = await ObtenerUsuarioAsync(EmailAdministrador);

        var login = await PostFormAsync(
            "/Account/Login",
            new Dictionary<string, string?>
            {
                ["Email"] = EmailAdministrador,
                ["Password"] = PasswordAdministrador
            },
            "/Account/Login");

        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        Assert.Contains(
            "/Account/CambiarPassword",
            login.Headers.Location?.OriginalString ?? string.Empty,
            StringComparison.OrdinalIgnoreCase);

        var accesoBloqueado = await Client.GetAsync("/Home/Index");

        Assert.Equal(HttpStatusCode.Redirect, accesoBloqueado.StatusCode);
        Assert.Contains(
            "/Account/CambiarPassword",
            accesoBloqueado.Headers.Location?.OriginalString ?? string.Empty,
            StringComparison.OrdinalIgnoreCase);

        var cambio = await PostFormAsync(
            "/Account/CambiarPassword",
            new Dictionary<string, string?>
            {
                ["PasswordActual"] = PasswordAdministrador,
                ["PasswordNueva"] = "NuevaClave123!",
                ["ConfirmarPassword"] = "NuevaClave123!"
            },
            "/Account/CambiarPassword");

        Assert.Equal(HttpStatusCode.Redirect, cambio.StatusCode);

        var inicio = await Client.GetAsync("/Home/Index");
        var html = await inicio.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, inicio.StatusCode);
        Assert.Contains("Bienvenido", html, StringComparison.OrdinalIgnoreCase);

        var auditoria = await ConsultarDbAsync(async dbContext => await dbContext.AuditoriaLogs
            .AsNoTracking()
            .Where(log => log.Entidad == nameof(ApplicationUser)
                && log.EntidadId == administrador.Id
                && log.Accion == AccionesAuditoria.Login)
            .SingleOrDefaultAsync());

        Assert.NotNull(auditoria);

        var cambioAuditado = await ConsultarDbAsync(async dbContext => await dbContext.AuditoriaLogs
            .AsNoTracking()
            .Where(log => log.Entidad == nameof(ApplicationUser)
                && log.EntidadId == administrador.Id
                && log.Accion == AccionesAuditoria.Editar
                && log.Notas == "Cambio de contraseña")
            .SingleOrDefaultAsync());

        Assert.NotNull(cambioAuditado);
    }

    [Fact]
    public async Task Login_con_password_incorrecta_registra_un_login_fallido()
    {
        var usuario = await CrearUsuarioAsync("fallo@hospitalbendana.com", "Clave123!");

        var respuesta = await PostFormAsync(
            "/Account/Login",
            new Dictionary<string, string?>
            {
                ["Email"] = usuario.Email,
                ["Password"] = "Incorrecta1!"
            },
            "/Account/Login");

        var html = await respuesta.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("incorrectos", html, StringComparison.OrdinalIgnoreCase);

        var auditoria = await ConsultarDbAsync(async dbContext => await dbContext.AuditoriaLogs
            .AsNoTracking()
            .Where(log => log.Accion == AccionesAuditoria.LoginFallido
                && log.EntidadId == usuario.Id)
            .ToListAsync());

        Assert.NotEmpty(auditoria);
    }

    [Fact]
    public async Task Login_acepta_correos_de_los_dominios_permitidos()
    {
        var usuario = await CrearUsuarioAsync("prueba.domino@gmail.com", "Clave123!");

        var login = await PostFormAsync(
            "/Account/Login",
            new Dictionary<string, string?>
            {
                ["Email"] = usuario.Email,
                ["Password"] = "Clave123!"
            },
            "/Account/Login");

        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
    }

    [Fact]
    public async Task Login_rechaza_dominios_fuera_de_la_lista_blanca()
    {
        await CrearUsuarioAsync("prueba.domino@yahoo.com", "Clave123!");

        var respuesta = await PostFormAsync(
            "/Account/Login",
            new Dictionary<string, string?>
            {
                ["Email"] = "prueba.domino@yahoo.com",
                ["Password"] = "Clave123!"
            },
            "/Account/Login");

        var html = await respuesta.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("Dominios aceptados", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Login_se_bloquea_al_alcanzar_el_maximo_de_intentos_fallidos()
    {
        var usuario = await CrearUsuarioAsync("bloqueo.integracion@hospitalbendana.com", "Clave123!");
        HttpResponseMessage? ultimoIntento = null;

        for (var intento = 0; intento < 5; intento++)
        {
            ultimoIntento = await PostFormAsync(
                "/Account/Login",
                new Dictionary<string, string?>
                {
                    ["Email"] = usuario.Email,
                    ["Password"] = "Incorrecta1!"
                },
                "/Account/Login");

            Assert.Equal(HttpStatusCode.OK, ultimoIntento.StatusCode);
        }

        var htmlBloqueo = await ultimoIntento!.Content.ReadAsStringAsync();

        Assert.Contains("bloqueada", htmlBloqueo, StringComparison.OrdinalIgnoreCase);

        var bloqueado = await ConsultarDbAsync(async dbContext => await dbContext.Users
            .AsNoTracking()
            .SingleAsync(usuarioDb => usuarioDb.Id == usuario.Id));

        Assert.True(bloqueado.LockoutEnd.HasValue);
        Assert.True(bloqueado.LockoutEnd > DateTimeOffset.UtcNow);

        var conPasswordCorrecta = await PostFormAsync(
            "/Account/Login",
            new Dictionary<string, string?>
            {
                ["Email"] = usuario.Email,
                ["Password"] = "Clave123!"
            },
            "/Account/Login");

        var htmlConPasswordCorrecta = await conPasswordCorrecta.Content.ReadAsStringAsync();

        Assert.Contains("bloqueada", htmlConPasswordCorrecta, StringComparison.OrdinalIgnoreCase);

        var intentosAuditados = await ConsultarDbAsync(async dbContext => await dbContext.AuditoriaLogs
            .AsNoTracking()
            .CountAsync(log => log.Accion == AccionesAuditoria.LoginFallido
                && log.EntidadId == usuario.Id));

        Assert.True(intentosAuditados >= 5);
    }
}
