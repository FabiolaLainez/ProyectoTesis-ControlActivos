using System.Globalization;
using System.Net;
using AssetManager.Domain.Entities;
using AssetManager.Domain.Security;
using AssetManager.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace AssetManager.IntegrationTests;

public sealed class AuditoriaIntegrationTests : IntegrationTestBase
{
    [Fact]
    public async Task Crear_usuario_genera_auditoria_sin_datos_sensibles()
    {
        var administrador = await IniciarSesionComoAdministradorAsync();

        var respuesta = await PostFormAsync(
            "/Usuarios/Crear",
            new Dictionary<string, string?>
            {
                ["Usuario.NombreCompleto"] = "Usuario Auditado",
                ["Usuario.Email"] = "auditado@hospitalbendana.com",
                ["Usuario.Activo"] = "true",
                ["Usuario.Rol"] = RolesSistema.Consulta
            },
            "/Usuarios/Crear");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);

        var creado = await ObtenerUsuarioAsync("auditado@hospitalbendana.com");

        var auditoria = await ConsultarDbAsync(async dbContext => await dbContext.AuditoriaLogs
            .AsNoTracking()
            .SingleOrDefaultAsync(log => log.Entidad == nameof(ApplicationUser)
                && log.EntidadId == creado.Id
                && log.Accion == AccionesAuditoria.Crear));

        Assert.NotNull(auditoria);
        Assert.Equal(administrador.Id, auditoria.UsuarioId);
        Assert.Null(auditoria.DatosAntes);

        var datosDespues = auditoria.DatosDespues ?? string.Empty;

        Assert.Contains("auditado@hospitalbendana.com", datosDespues, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("PasswordHash", datosDespues, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Temporal1!", datosDespues, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Editar_y_desactivar_usuario_genera_auditoria()
    {
        await IniciarSesionComoAdministradorAsync();

        var usuario = await CrearUsuarioAsync(
            "editado@hospitalbendana.com",
            "Clave123!",
            debeCambiarPassword: false,
            RolesSistema.Consulta);

        var edicion = await PostFormAsync(
            "/Usuarios/Editar",
            new Dictionary<string, string?>
            {
                ["Id"] = usuario.Id,
                ["NombreCompleto"] = "Nombre Editado",
                ["Email"] = usuario.Email,
                ["Rol"] = RolesSistema.Consulta,
                ["Activo"] = "true"
            },
            $"/Usuarios/Editar/{usuario.Id}");

        Assert.Equal(HttpStatusCode.Redirect, edicion.StatusCode);

        var desactivacion = await PostFormAsync(
            "/Usuarios/CambiarEstado",
            new Dictionary<string, string?>
            {
                ["id"] = usuario.Id,
                ["activo"] = "false"
            },
            $"/Usuarios/Detalle/{usuario.Id}");

        Assert.Equal(HttpStatusCode.Redirect, desactivacion.StatusCode);

        var auditoria = await ConsultarDbAsync(async dbContext => await dbContext.AuditoriaLogs
            .AsNoTracking()
            .Where(log => log.Entidad == nameof(ApplicationUser)
                && log.EntidadId == usuario.Id
                && log.Accion == AccionesAuditoria.Editar)
            .OrderBy(log => log.Id)
            .ToListAsync());

        Assert.Contains(
            auditoria,
            log => (log.DatosAntes ?? string.Empty).Contains("Usuario editado", StringComparison.Ordinal)
                && (log.DatosDespues ?? string.Empty).Contains("Nombre Editado", StringComparison.Ordinal));

        Assert.Contains(
            auditoria,
            log => (log.DatosDespues ?? string.Empty).Contains("\"Activo\":false", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Crear_y_editar_rol_genera_auditoria_de_rol_y_permisos()
    {
        await IniciarSesionComoAdministradorAsync();

        var idsPermisos = await ConsultarDbAsync(async dbContext => await dbContext.Permisos
            .AsNoTracking()
            .Where(permiso => permiso.Clave == PermisosSistema.UsuariosVer
                || permiso.Clave == PermisosSistema.AuditoriaVer)
            .ToDictionaryAsync(permiso => permiso.Clave, permiso => permiso.Id));

        var permisoUsuarios = idsPermisos[PermisosSistema.UsuariosVer].ToString(CultureInfo.InvariantCulture);
        var permisoAuditoria = idsPermisos[PermisosSistema.AuditoriaVer].ToString(CultureInfo.InvariantCulture);

        var creacion = await PostFormAsync(
            "/Roles/Crear",
            new List<KeyValuePair<string, string?>>
            {
                new("Rol.Nombre", "Auditor"),
                new("Rol.Descripcion", "Rol de auditoría"),
                new("Rol.PermisosSeleccionados", permisoUsuarios),
                new("Rol.PermisosSeleccionados", permisoAuditoria)
            },
            "/Roles/Crear");

        Assert.Equal(HttpStatusCode.Redirect, creacion.StatusCode);

        var rol = await ConsultarDbAsync(async dbContext => await dbContext.Roles
            .AsNoTracking()
            .SingleAsync(rolDb => rolDb.Name == "Auditor"));

        var auditoriaRol = await ConsultarDbAsync(async dbContext => await dbContext.AuditoriaLogs
            .AsNoTracking()
            .SingleOrDefaultAsync(log => log.Entidad == nameof(Rol)
                && log.EntidadId == rol.Id
                && log.Accion == AccionesAuditoria.Crear));

        Assert.NotNull(auditoriaRol);

        var auditoriaPermisos = await ConsultarDbAsync(async dbContext => await dbContext.AuditoriaLogs
            .AsNoTracking()
            .SingleOrDefaultAsync(log => log.Entidad == nameof(RolPermiso)
                && log.EntidadId == rol.Id
                && log.Accion == AccionesAuditoria.Crear));

        Assert.NotNull(auditoriaPermisos);
        Assert.Contains(permisoUsuarios, auditoriaPermisos.DatosDespues ?? string.Empty, StringComparison.Ordinal);
        Assert.Contains(permisoAuditoria, auditoriaPermisos.DatosDespues ?? string.Empty, StringComparison.Ordinal);

        var edicion = await PostFormAsync(
            $"/Roles/Editar/{rol.Id}",
            new List<KeyValuePair<string, string?>>
            {
                new("Rol.Nombre", "Auditor"),
                new("Rol.Descripcion", "Rol de auditoría actualizado"),
                new("Rol.PermisosSeleccionados", permisoUsuarios)
            },
            $"/Roles/Editar/{rol.Id}");

        Assert.Equal(HttpStatusCode.Redirect, edicion.StatusCode);

        var auditoriaEdicion = await ConsultarDbAsync(async dbContext => await dbContext.AuditoriaLogs
            .AsNoTracking()
            .SingleOrDefaultAsync(log => log.Entidad == nameof(Rol)
                && log.EntidadId == rol.Id
                && log.Accion == AccionesAuditoria.Editar));

        Assert.NotNull(auditoriaEdicion);
        Assert.Contains(
            "Rol de auditoría actualizado",
            auditoriaEdicion.DatosDespues ?? string.Empty,
            StringComparison.Ordinal);

        var auditoriaPermisoQuitado = await ConsultarDbAsync(async dbContext => await dbContext.AuditoriaLogs
            .AsNoTracking()
            .SingleOrDefaultAsync(log => log.Entidad == nameof(RolPermiso)
                && log.EntidadId == rol.Id
                && log.Accion == AccionesAuditoria.Eliminar));

        Assert.NotNull(auditoriaPermisoQuitado);
        Assert.Contains(permisoAuditoria, auditoriaPermisoQuitado.DatosAntes ?? string.Empty, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Editar_configuracion_genera_auditoria_e_invalida_la_cache()
    {
        await IniciarSesionComoAdministradorAsync();

        var rutaImagenes = CrearDirectorioTemporal();

        var antes = await Client.GetAsync("/Configuracion");
        var htmlAntes = await antes.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, antes.StatusCode);
        Assert.Contains("Hospital Benda", htmlAntes, StringComparison.Ordinal);

        var respuesta = await PostFormAsync(
            "/Configuracion",
            new Dictionary<string, string?>
            {
                ["NombreEmpresa"] = "Empresa Auditada",
                ["Telefono"] = "555-0100",
                ["Direccion"] = "Calle 1",
                ["EmailContacto"] = "contacto@hospitalbendana.com",
                ["ImagenesPath"] = rutaImagenes,
                ["LogoPath"] = "/images/logo.png"
            },
            "/Configuracion");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);

        var despues = await Client.GetAsync("/Configuracion");
        var htmlDespues = await despues.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, despues.StatusCode);
        Assert.Contains("Empresa Auditada", htmlDespues, StringComparison.Ordinal);
        Assert.DoesNotContain("Hospital Benda", htmlDespues, StringComparison.Ordinal);

        var auditoria = await ConsultarDbAsync(async dbContext => await dbContext.AuditoriaLogs
            .AsNoTracking()
            .Where(log => log.Entidad == nameof(ConfiguracionGeneral)
                && log.EntidadId == ConfiguracionGeneral.IdUnico.ToString(CultureInfo.InvariantCulture)
                && log.Accion == AccionesAuditoria.Editar)
            .OrderByDescending(log => log.Id)
            .FirstOrDefaultAsync());

        Assert.NotNull(auditoria);
        Assert.Contains("Hospital Benda", auditoria.DatosAntes ?? string.Empty, StringComparison.Ordinal);
        Assert.Contains("Empresa Auditada", auditoria.DatosDespues ?? string.Empty, StringComparison.Ordinal);
    }

    private async Task<ApplicationUser> IniciarSesionComoAdministradorAsync()
    {
        var email = "admin.pruebas@hospitalbendana.com";
        var usuario = await CrearUsuarioAsync(
            email,
            "Clave123!",
            debeCambiarPassword: false,
            RolesSistema.Administrador);

        await IniciarSesionAsync(email, "Clave123!");
        return usuario;
    }
}
