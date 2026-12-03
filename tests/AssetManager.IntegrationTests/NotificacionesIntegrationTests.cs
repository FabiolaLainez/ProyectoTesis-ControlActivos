using System.Net;
using AssetManager.Application.Interfaces;
using AssetManager.Domain.Entities;
using AssetManager.Domain.Security;
using AssetManager.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssetManager.IntegrationTests;

public sealed class NotificacionesIntegrationTests : IntegrationTestBase
{
    private const string CorreoJefe = "jefe.enfermeria@hospitalbendana.com";
    private const string CorreoEncargado = "encargado.af@hospitalbendana.com";

    [Fact]
    public async Task Pantalla_notificaciones_es_visible_para_el_administrador()
    {
        await IniciarSesionComoAdministradorAsync();

        var respuesta = await Client.GetAsync("/Notificaciones");
        var html = await respuesta.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("Notificaciones", html, StringComparison.Ordinal);
        Assert.Contains("constancia de bajas", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Usuario_sin_permiso_es_redirigido_a_acceso_denegado()
    {
        await CrearRolAsync("SinNotificaciones");

        var usuario = await CrearUsuarioAsync(
            "sin.notificaciones@hospitalbendana.com",
            "Clave123!",
            debeCambiarPassword: false,
            "SinNotificaciones");

        await IniciarSesionAsync(usuario.Email!, "Clave123!");

        var respuesta = await Client.GetAsync("/Notificaciones");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        Assert.Contains(
            "/Account/AccesoDenegado",
            respuesta.Headers.Location?.OriginalString ?? string.Empty,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Generar_alertas_registra_la_notificacion_y_envia_el_correo()
    {
        await ConfigurarCorreosAsync(CorreoJefe, CorreoEncargado);
        await AgregarActivoPorVencerAsync("999-NOTIF");

        var generadas = await GenerarAlertasAsync();

        Assert.Equal(1, generadas);

        var notificacion = await ConsultarDbAsync(async dbContext =>
            await dbContext.Notificaciones
                .AsNoTracking()
                .SingleOrDefaultAsync(n => n.CodigoActivo == "999-NOTIF"));

        Assert.NotNull(notificacion);
        Assert.Equal(EstadosEnvioNotificacion.Enviada, notificacion.EstadoEnvio);
        Assert.Contains(CorreoJefe, notificacion.Destinatarios, StringComparison.Ordinal);
        Assert.Contains(CorreoEncargado, notificacion.Destinatarios, StringComparison.Ordinal);

        Assert.Contains(
            Factory.Correo.Mensajes,
            correo => correo.Destinatario == CorreoJefe
                && correo.Asunto.Contains("999-NOTIF", StringComparison.Ordinal));

        Assert.Contains(
            Factory.Correo.Mensajes,
            correo => correo.Destinatario == CorreoEncargado);

        await IniciarSesionComoAdministradorAsync();

        var html = await (await Client.GetAsync("/Notificaciones")).Content.ReadAsStringAsync();

        Assert.Contains("999-NOTIF", html, StringComparison.Ordinal);
        Assert.Contains("Enviada", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Reenviar_correo_vuelve_a_enviarlo_y_actualiza_el_estado()
    {
        var notificacion = await SembrarNotificacionErrorAsync();

        await IniciarSesionComoAdministradorAsync();

        var respuesta = await PostFormAsync(
            $"/Notificaciones/Reenviar/{notificacion.Id}",
            new Dictionary<string, string?>(),
            $"/Notificaciones/Detalle/{notificacion.Id}");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);

        var despues = await ConsultarDbAsync(async dbContext =>
            await dbContext.Notificaciones
                .AsNoTracking()
                .SingleAsync(n => n.Id == notificacion.Id));

        Assert.Equal(EstadosEnvioNotificacion.Enviada, despues.EstadoEnvio);
        Assert.Equal(2, despues.Intentos);
        Assert.NotNull(despues.FechaEnvio);

        Assert.Contains(
            Factory.Correo.Mensajes,
            correo => correo.Destinatario == CorreoJefe
                && correo.Asunto.Contains("EQ-REENVIO", StringComparison.Ordinal));

        var detalle = await (await Client.GetAsync($"/Notificaciones/Detalle/{notificacion.Id}"))
            .Content.ReadAsStringAsync();

        Assert.Contains("Enviada", detalle, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Reenviar_requiere_el_permiso_de_edicion()
    {
        var notificacion = await SembrarNotificacionErrorAsync();

        // El rol Consulta tiene Notificaciones.Ver pero no Notificaciones.Editar.
        var usuario = await CrearUsuarioAsync(
            "consulta.notificaciones@hospitalbendana.com",
            "Clave123!",
            debeCambiarPassword: false,
            RolesSistema.Consulta);

        await IniciarSesionAsync(usuario.Email!, "Clave123!");

        var respuesta = await PostFormAsync(
            $"/Notificaciones/Reenviar/{notificacion.Id}",
            new Dictionary<string, string?>(),
            $"/Notificaciones/Detalle/{notificacion.Id}");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        Assert.Contains(
            "/Account/AccesoDenegado",
            respuesta.Headers.Location?.OriginalString ?? string.Empty,
            StringComparison.OrdinalIgnoreCase);

        var despues = await ConsultarDbAsync(async dbContext =>
            await dbContext.Notificaciones
                .AsNoTracking()
                .SingleAsync(n => n.Id == notificacion.Id));

        Assert.Equal(EstadosEnvioNotificacion.Error, despues.EstadoEnvio);
        Assert.Empty(Factory.Correo.Mensajes);
    }

    [Fact]
    public async Task La_campana_superior_muestra_las_alertas_activas_y_se_oculta_tras_la_baja()
    {
        await ConfigurarCorreosAsync(CorreoJefe);
        await AgregarActivoPorVencerAsync("998-CAMPANA");
        await GenerarAlertasAsync();

        await IniciarSesionComoAdministradorAsync();

        var html = await (await Client.GetAsync("/")).Content.ReadAsStringAsync();

        Assert.Contains("Alertas de fin de vida útil (1)", html, StringComparison.Ordinal);
        Assert.Contains("998-CAMPANA", html, StringComparison.Ordinal);

        // Al dar de baja el activo, la alerta deja de estar activa.
        await ConsultarDbAsync(async dbContext =>
        {
            var activo = await dbContext.Activos
                .SingleAsync(a => a.Codigo == "998-CAMPANA");
            activo.Estado = "Baja";
            await dbContext.SaveChangesAsync();
            return 0;
        });

        html = await (await Client.GetAsync("/")).Content.ReadAsStringAsync();

        Assert.Contains("Alertas de fin de vida útil (0)", html, StringComparison.Ordinal);
        Assert.Contains("No hay alertas pendientes", html, StringComparison.Ordinal);
        Assert.DoesNotContain("998-CAMPANA", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Flujo_en_cascada_juego_de_jefe_y_encargado_autorizan()
    {
        await ConfigurarCorreosAsync(CorreoJefe);
        await ConfigurarEncargadoAfAsync(CorreoEncargado);
        await AgregarActivoPorVencerAsync("997-AUTORIZA");
        await GenerarAlertasAsync();

        var notificacion = await ConsultarDbAsync(async dbContext =>
            await dbContext.Notificaciones
                .AsNoTracking()
                .SingleAsync(n => n.CodigoActivo == "997-AUTORIZA"));

        Assert.Equal(EstadosAutorizacion.Pendiente, notificacion.EstadoAutorizacion);
        Assert.NotNull(notificacion.FechaSolicitud);

        // La solicitud (etapa 1) salió hacia el jefe de área.
        Assert.Contains(
            Factory.Correo.Mensajes,
            correo => correo.Destinatario == CorreoJefe
                && correo.Asunto.Contains("(1/2)", StringComparison.Ordinal)
                && correo.CuerpoHtml.Contains("/Notificaciones/Detalle/", StringComparison.Ordinal));

        // Etapa 1: el jefe de área aprueba.
        var jefe = await CrearUsuarioAsync(
            "jefe.autoriza@hospitalbendana.com",
            "Clave123!",
            debeCambiarPassword: false,
            RolesSistema.JefeDepartamento);

        await IniciarSesionAsync(jefe.Email!, "Clave123!");

        var aprobacionJefe = await PostFormAsync(
            $"/Notificaciones/Autorizar/{notificacion.Id}",
            new Dictionary<string, string?>(),
            $"/Notificaciones/Detalle/{notificacion.Id}");

        Assert.Equal(HttpStatusCode.Redirect, aprobacionJefe.StatusCode);

        var trasJefe = await ConsultarDbAsync(async dbContext =>
            await dbContext.Notificaciones
                .AsNoTracking()
                .SingleAsync(n => n.Id == notificacion.Id));

        Assert.Equal(EstadosAutorizacion.PendienteEncargado, trasJefe.EstadoAutorizacion);
        Assert.Contains(jefe.Email!, trasJefe.JefeApruebaPor, StringComparison.OrdinalIgnoreCase);

        // La etapa 2 avisa al encargado AF.
        Assert.Contains(
            Factory.Correo.Mensajes,
            correo => correo.Destinatario == CorreoEncargado
                && correo.Asunto.Contains("(2/2)", StringComparison.Ordinal));

        // Etapa 2: el encargado AF aprueba.
        await CerrarSesionAsync();

        var encargado = await CrearUsuarioAsync(
            "encargado.autoriza@hospitalbendana.com",
            "Clave123!",
            debeCambiarPassword: false,
            RolesSistema.EncargadoAf);

        await IniciarSesionAsync(encargado.Email!, "Clave123!");

        var aprobacionEncargado = await PostFormAsync(
            $"/Notificaciones/Autorizar/{notificacion.Id}",
            new Dictionary<string, string?>(),
            $"/Notificaciones/Detalle/{notificacion.Id}");

        Assert.Equal(HttpStatusCode.Redirect, aprobacionEncargado.StatusCode);

        var final = await ConsultarDbAsync(async dbContext =>
            await dbContext.Notificaciones
                .AsNoTracking()
                .SingleAsync(n => n.Id == notificacion.Id));

        Assert.Equal(EstadosAutorizacion.Autorizada, final.EstadoAutorizacion);
        Assert.Contains(encargado.Email!, final.EncargadoApruebaPor, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(final.EncargadoApruebaFecha);

        // Confirmación final a jefes y encargado.
        Assert.Contains(
            Factory.Correo.Mensajes,
            correo => correo.Asunto.StartsWith("Baja autorizada", StringComparison.Ordinal));
    }

    [Fact]
    public async Task La_etapa_no_correspondiente_no_puede_aprobar()
    {
        await ConfigurarCorreosAsync(CorreoJefe);
        await ConfigurarEncargadoAfAsync(CorreoEncargado);
        await AgregarActivoPorVencerAsync("996-ETAPA");
        await GenerarAlertasAsync();

        var notificacion = await ConsultarDbAsync(async dbContext =>
            await dbContext.Notificaciones
                .AsNoTracking()
                .SingleAsync(n => n.CodigoActivo == "996-ETAPA"));

        // El encargado intenta aprobar la etapa que corresponde al jefe.
        var encargado = await CrearUsuarioAsync(
            "encargado.etapa@hospitalbendana.com",
            "Clave123!",
            debeCambiarPassword: false,
            RolesSistema.EncargadoAf);

        await IniciarSesionAsync(encargado.Email!, "Clave123!");

        var respuesta = await PostFormAsync(
            $"/Notificaciones/Autorizar/{notificacion.Id}",
            new Dictionary<string, string?>(),
            $"/Notificaciones/Detalle/{notificacion.Id}");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);

        var despues = await ConsultarDbAsync(async dbContext =>
            await dbContext.Notificaciones
                .AsNoTracking()
                .SingleAsync(n => n.Id == notificacion.Id));

        Assert.Equal(EstadosAutorizacion.Pendiente, despues.EstadoAutorizacion);
        Assert.Null(despues.JefeApruebaPor);
    }

    [Fact]
    public async Task Rechazo_con_motivo_detiene_el_flujo_y_notifica()
    {
        await ConfigurarCorreosAsync(CorreoJefe);
        await ConfigurarEncargadoAfAsync(CorreoEncargado);
        await AgregarActivoPorVencerAsync("995-RECHAZO");
        await GenerarAlertasAsync();

        var notificacion = await ConsultarDbAsync(async dbContext =>
            await dbContext.Notificaciones
                .AsNoTracking()
                .SingleAsync(n => n.CodigoActivo == "995-RECHAZO"));

        var jefe = await CrearUsuarioAsync(
            "jefe.rechazo@hospitalbendana.com",
            "Clave123!",
            debeCambiarPassword: false,
            RolesSistema.JefeDepartamento);

        await IniciarSesionAsync(jefe.Email!, "Clave123!");

        var respuesta = await PostFormAsync(
            $"/Notificaciones/Rechazar/{notificacion.Id}",
            new Dictionary<string, string?> { ["motivo"] = "El equipo todavía es necesario en la sala." },
            $"/Notificaciones/Detalle/{notificacion.Id}");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);

        var despues = await ConsultarDbAsync(async dbContext =>
            await dbContext.Notificaciones
                .AsNoTracking()
                .SingleAsync(n => n.Id == notificacion.Id));

        Assert.Equal(EstadosAutorizacion.Rechazada, despues.EstadoAutorizacion);
        Assert.Contains("sala", despues.RechazoMotivo, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(despues.RechazoFecha);

        Assert.Contains(
            Factory.Correo.Mensajes,
            correo => correo.Asunto.StartsWith("Baja rechazada", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Rechazo_sin_motivo_no_modifica_la_notificacion()
    {
        await ConfigurarCorreosAsync(CorreoJefe);
        await AgregarActivoPorVencerAsync("994-SIN-MOTIVO");
        await GenerarAlertasAsync();

        var notificacion = await ConsultarDbAsync(async dbContext =>
            await dbContext.Notificaciones
                .AsNoTracking()
                .SingleAsync(n => n.CodigoActivo == "994-SIN-MOTIVO"));

        var jefe = await CrearUsuarioAsync(
            "jefe.sinmotivo@hospitalbendana.com",
            "Clave123!",
            debeCambiarPassword: false,
            RolesSistema.JefeDepartamento);

        await IniciarSesionAsync(jefe.Email!, "Clave123!");

        await PostFormAsync(
            $"/Notificaciones/Rechazar/{notificacion.Id}",
            new Dictionary<string, string?> { ["motivo"] = " " },
            $"/Notificaciones/Detalle/{notificacion.Id}");

        var despues = await ConsultarDbAsync(async dbContext =>
            await dbContext.Notificaciones
                .AsNoTracking()
                .SingleAsync(n => n.Id == notificacion.Id));

        Assert.Equal(EstadosAutorizacion.Pendiente, despues.EstadoAutorizacion);
        Assert.Null(despues.RechazoMotivo);
    }

    [Fact]
    public async Task Quien_no_tiene_el_permiso_no_puede_autorizar()
    {
        await ConfigurarCorreosAsync(CorreoJefe);
        await AgregarActivoPorVencerAsync("993-SIN-PERMISO");
        await GenerarAlertasAsync();

        var notificacion = await ConsultarDbAsync(async dbContext =>
            await dbContext.Notificaciones
                .AsNoTracking()
                .SingleAsync(n => n.CodigoActivo == "993-SIN-PERMISO"));

        // El rol Consulta tiene Notificaciones.Ver pero no Notificaciones.Autorizar.
        var consulta = await CrearUsuarioAsync(
            "consulta.autoriza@hospitalbendana.com",
            "Clave123!",
            debeCambiarPassword: false,
            RolesSistema.Consulta);

        await IniciarSesionAsync(consulta.Email!, "Clave123!");

        var respuesta = await PostFormAsync(
            $"/Notificaciones/Autorizar/{notificacion.Id}",
            new Dictionary<string, string?>(),
            $"/Notificaciones/Detalle/{notificacion.Id}");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        Assert.Contains(
            "/Account/AccesoDenegado",
            respuesta.Headers.Location?.OriginalString ?? string.Empty,
            StringComparison.OrdinalIgnoreCase);

        var despues = await ConsultarDbAsync(async dbContext =>
            await dbContext.Notificaciones
                .AsNoTracking()
                .SingleAsync(n => n.Id == notificacion.Id));

        Assert.Equal(EstadosAutorizacion.Pendiente, despues.EstadoAutorizacion);
    }

    private async Task CerrarSesionAsync()
    {
        var respuesta = await PostFormAsync(
            "/Account/Logout",
            new Dictionary<string, string?>(),
            "/");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
    }

    private async Task ConfigurarEncargadoAfAsync(params string[] correos)
    {
        await ConsultarDbAsync(async dbContext =>
        {
            var configuracion = await dbContext.ConfiguracionesGenerales
                .FirstOrDefaultAsync(c => c.Id == ConfiguracionGeneral.IdUnico);

            if (configuracion is null)
            {
                configuracion = new ConfiguracionGeneral
                {
                    Id = ConfiguracionGeneral.IdUnico,
                    NombreEmpresa = "Hospital Bendaña",
                    ImagenesPath = @"C:\AssetManager\Fotos"
                };
                dbContext.ConfiguracionesGenerales.Add(configuracion);
            }

            configuracion.EmailsEncargadoAf = string.Join("; ", correos);
            await dbContext.SaveChangesAsync();
            return 0;
        });
    }

    private async Task<int> GenerarAlertasAsync()
    {
        using var alcance = Factory.Services.CreateScope();
        var servicio = alcance.ServiceProvider.GetRequiredService<INotificacionService>();
        return await servicio.GenerarAlertasVidaUtilAsync();
    }

    private async Task ConfigurarCorreosAsync(params string[] correos)
    {
        await ConsultarDbAsync(async dbContext =>
        {
            var configuracion = await dbContext.ConfiguracionesGenerales
                .FirstOrDefaultAsync(c => c.Id == ConfiguracionGeneral.IdUnico);

            if (configuracion is null)
            {
                configuracion = new ConfiguracionGeneral
                {
                    Id = ConfiguracionGeneral.IdUnico,
                    NombreEmpresa = "Hospital Bendaña",
                    ImagenesPath = @"C:\AssetManager\Fotos"
                };
                dbContext.ConfiguracionesGenerales.Add(configuracion);
            }

            configuracion.EmailsNotificacionBajas = string.Join("; ", correos);
            await dbContext.SaveChangesAsync();
            return 0;
        });
    }

    private async Task AgregarActivoPorVencerAsync(string codigo)
    {
        // Fecha de factura hace 5 años y 10 días: el fin de vida útil ocurre
        // en 10 días, dentro de la ventana de 30 días de anticipación.
        await ConsultarDbAsync(async dbContext =>
        {
            dbContext.Activos.Add(new Activo
            {
                Codigo = codigo,
                CodigoInventario = codigo,
                DescripcionEquipo = "Equipo por vencer",
                CentroCostosDepartamento = "Enfermería",
                Ubicacion = "Piso 1",
                Marca = "Genérica",
                Estado = "Operativo",
                Linea = "Equipo",
                Tipo = "Propio",
                Responsable = "María López",
                FechaFactura = DateTime.UtcNow.Date.AddYears(-5).AddDays(10)
            });

            await dbContext.SaveChangesAsync();
            return 0;
        });
    }

    private async Task<Notificacion> SembrarNotificacionErrorAsync()
    {
        var notificacion = new Notificacion
        {
            Tipo = TiposNotificacion.FinVidaUtil,
            CodigoActivo = "EQ-REENVIO",
            DescripcionActivo = "Equipo de prueba",
            CentroCostosDepartamento = "Enfermería",
            Responsable = "María López",
            EstadoActivo = "Operativo",
            FechaFinVidaUtil = DateTime.UtcNow.Date.AddDays(-5),
            Asunto = "Alerta de fin de vida útil: EQ-REENVIO — Equipo de prueba",
            CuerpoHtml = "<p>Equipo EQ-REENVIO próximo al fin de su vida útil.</p>",
            Destinatarios = CorreoJefe,
            EstadoEnvio = EstadosEnvioNotificacion.Error,
            ErrorEnvio = "No se pudo enviar el correo.",
            Intentos = 1
        };

        await ConsultarDbAsync(async dbContext =>
        {
            dbContext.Notificaciones.Add(notificacion);
            await dbContext.SaveChangesAsync();
            return 0;
        });

        return notificacion;
    }

    private async Task<ApplicationUser> IniciarSesionComoAdministradorAsync()
    {
        var email = "admin.notificaciones@hospitalbendana.com";
        var usuario = await CrearUsuarioAsync(
            email,
            "Clave123!",
            debeCambiarPassword: false,
            RolesSistema.Administrador);

        await IniciarSesionAsync(email, "Clave123!");
        return usuario;
    }
}
