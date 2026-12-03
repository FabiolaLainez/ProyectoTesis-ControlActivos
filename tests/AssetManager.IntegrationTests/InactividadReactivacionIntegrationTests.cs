using System.Net;
using AssetManager.Application.Interfaces;
using AssetManager.Domain.Security;
using AssetManager.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssetManager.IntegrationTests;

public sealed class InactividadReactivacionIntegrationTests : IntegrationTestBase
{
    [Fact]
    public async Task Desactiva_usuarios_inactivos_y_excluye_administradores()
    {
        var inactivo = await CrearUsuarioAsync(
            "inactivo@hospitalbendana.com",
            "Clave123!",
            debeCambiarPassword: false,
            RolesSistema.Consulta);

        var reciente = await CrearUsuarioAsync(
            "reciente@hospitalbendana.com",
            "Clave123!",
            debeCambiarPassword: false,
            RolesSistema.Consulta);

        var administrador = await CrearUsuarioAsync(
            "admin.inactivo@hospitalbendana.com",
            "Clave123!",
            debeCambiarPassword: false,
            RolesSistema.Administrador);

        await EstablecerUltimoAccesoAsync(inactivo.Id, DateTime.UtcNow.AddDays(-100));
        await EstablecerUltimoAccesoAsync(reciente.Id, DateTime.UtcNow.AddDays(-10));
        await EstablecerUltimoAccesoAsync(administrador.Id, DateTime.UtcNow.AddDays(-100));

        var desactivados = await EjecutarDesactivacionAsync();

        Assert.Equal(1, desactivados);

        var inactivoActualizado = await ObtenerUsuarioAsync(inactivo.Email!);
        Assert.False(inactivoActualizado.Activo);
        Assert.True(inactivoActualizado.DesactivadoPorInactividad);

        var recienteActualizado = await ObtenerUsuarioAsync(reciente.Email!);
        Assert.True(recienteActualizado.Activo);

        var administradorActualizado = await ObtenerUsuarioAsync(administrador.Email!);
        Assert.True(administradorActualizado.Activo);
        Assert.False(administradorActualizado.DesactivadoPorInactividad);

        var auditoria = await ConsultarDbAsync(dbContext => dbContext.AuditoriaLogs
            .Where(registro => registro.EntidadId == inactivo.Id)
            .ToListAsync());

        Assert.Contains(
            auditoria,
            registro => registro.Notas is not null
                && registro.Notas.Contains("inactividad", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Reactiva_cuenta_con_el_codigo_enviado_por_correo()
    {
        var usuario = await CrearUsuarioAsync(
            "reactivar@hospitalbendana.com",
            "Clave123!",
            debeCambiarPassword: false,
            RolesSistema.Consulta);

        await EstablecerUltimoAccesoAsync(usuario.Id, DateTime.UtcNow.AddDays(-100));
        await EjecutarDesactivacionAsync();

        var solicitud = await PostFormAsync(
            "/Account/ReactivarCuenta",
            new Dictionary<string, string?>
            {
                ["Email"] = usuario.Email
            },
            "/Account/ReactivarCuenta");

        Assert.Equal(HttpStatusCode.Redirect, solicitud.StatusCode);
        Assert.Contains(
            "/Account/ValidarReactivacion",
            solicitud.Headers.Location?.OriginalString ?? string.Empty,
            StringComparison.OrdinalIgnoreCase);

        var codigo = Factory.Correo.ObtenerUltimoCodigo(usuario.Email!);
        Assert.NotNull(codigo);
        Assert.Matches("^[0-9]{6}$", codigo);

        var validacion = await PostFormAsync(
            "/Account/ValidarReactivacion",
            new Dictionary<string, string?>
            {
                ["Email"] = usuario.Email,
                ["Codigo"] = codigo
            },
            $"/Account/ValidarReactivacion?email={Uri.EscapeDataString(usuario.Email!)}");

        Assert.Equal(HttpStatusCode.Redirect, validacion.StatusCode);
        Assert.Contains(
            "/Account/Login",
            validacion.Headers.Location?.OriginalString ?? string.Empty,
            StringComparison.OrdinalIgnoreCase);

        var reactivado = await ObtenerUsuarioAsync(usuario.Email!);
        Assert.True(reactivado.Activo);
        Assert.False(reactivado.DesactivadoPorInactividad);
        Assert.Null(reactivado.CodigoReactivacionHash);
        Assert.Null(reactivado.CodigoReactivacionExpira);

        var login = await IniciarSesionAsync(usuario.Email!, "Clave123!");
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
    }

    [Fact]
    public async Task Rechaza_codigo_incorrecto_y_mantiene_la_cuenta_desactivada()
    {
        var usuario = await CrearUsuarioAsync(
            "codigo.incorrecto@hospitalbendana.com",
            "Clave123!",
            debeCambiarPassword: false,
            RolesSistema.Consulta);

        await EstablecerUltimoAccesoAsync(usuario.Id, DateTime.UtcNow.AddDays(-100));
        await EjecutarDesactivacionAsync();

        await PostFormAsync(
            "/Account/ReactivarCuenta",
            new Dictionary<string, string?>
            {
                ["Email"] = usuario.Email
            },
            "/Account/ReactivarCuenta");

        var codigo = Factory.Correo.ObtenerUltimoCodigo(usuario.Email!) ?? "000000";
        var incorrecto = string.Equals(codigo, "000000", StringComparison.Ordinal) ? "111111" : "000000";

        var respuesta = await PostFormAsync(
            "/Account/ValidarReactivacion",
            new Dictionary<string, string?>
            {
                ["Email"] = usuario.Email,
                ["Codigo"] = incorrecto
            },
            $"/Account/ValidarReactivacion?email={Uri.EscapeDataString(usuario.Email!)}");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

        var html = await respuesta.Content.ReadAsStringAsync();
        Assert.Contains("no es v", html, StringComparison.OrdinalIgnoreCase);

        var usuarioActual = await ObtenerUsuarioAsync(usuario.Email!);
        Assert.False(usuarioActual.Activo);
        Assert.True(usuarioActual.DesactivadoPorInactividad);
    }

    [Fact]
    public async Task No_envia_codigo_a_cuentas_desactivadas_por_un_administrador()
    {
        var usuario = await CrearUsuarioAsync(
            "desactivada.manual@hospitalbendana.com",
            "Clave123!",
            debeCambiarPassword: false,
            RolesSistema.Consulta);

        await ConsultarDbAsync(async dbContext =>
        {
            await dbContext.Users
                .Where(actual => actual.Id == usuario.Id)
                .ExecuteUpdateAsync(actualizacion => actualizacion
                    .SetProperty(actual => actual.Activo, false)
                    .SetProperty(actual => actual.DesactivadoPorInactividad, false));

            return true;
        });

        var respuesta = await PostFormAsync(
            "/Account/ReactivarCuenta",
            new Dictionary<string, string?>
            {
                ["Email"] = usuario.Email
            },
            "/Account/ReactivarCuenta");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        Assert.Null(Factory.Correo.ObtenerUltimoCodigo(usuario.Email!));
    }

    private Task EstablecerUltimoAccesoAsync(string id, DateTime fecha) =>
        ConsultarDbAsync(async dbContext =>
        {
            await dbContext.Users
                .Where(usuario => usuario.Id == id)
                .ExecuteUpdateAsync(actualizacion => actualizacion
                    .SetProperty(usuario => usuario.UltimoAcceso, fecha));

            return true;
        });

    private async Task<int> EjecutarDesactivacionAsync()
    {
        using var alcance = Factory.Services.CreateScope();
        var servicio = alcance.ServiceProvider.GetRequiredService<IUsuarioInactividadService>();

        return await servicio.DesactivarInactivosAsync();
    }
}
