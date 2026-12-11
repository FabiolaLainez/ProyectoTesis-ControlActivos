using System.Net;
using AssetManager.Application.Dtos.Activos;
using AssetManager.Application.Interfaces;
using AssetManager.Domain.Entities;
using AssetManager.Domain.Security;
using AssetManager.Infrastructure.Data;
using AssetManager.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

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

    [Fact]
    public async Task Baja_desde_el_catalogo_deja_constancia_consultable_por_codigo()
    {
        await ConfigurarCorreosAsync(CorreoJefe);
        await AgregarActivoAsync("992-BAJA-CAT", estado: "Operativo");

        // Dar de baja desde el servicio del catálogo (mismo camino que el formulario).
        using (var alcance = Factory.Services.CreateScope())
        {
            var servicio = alcance.ServiceProvider.GetRequiredService<IActivoService>();
            var dto = await servicio.ObtenerAsync("992-BAJA-CAT");

            Assert.NotNull(dto);
            dto.Estado = "Baja";

            var resultado = await servicio.ActualizarAsync(dto, [], [], rutaFacturaPdf: null);

            Assert.True(resultado.Exito, resultado.Mensaje);
        }

        var constancia = await ConsultarDbAsync(async db =>
            await db.Notificaciones.AsNoTracking()
                .SingleOrDefaultAsync(n => n.CodigoActivo == "992-BAJA-CAT"));

        Assert.NotNull(constancia);
        Assert.Equal(TiposNotificacion.Baja, constancia.Tipo);
        Assert.Equal(EstadosEnvioNotificacion.SinCorreo, constancia.EstadoEnvio);
        Assert.Equal(EstadosAutorizacion.Ejecutada, constancia.EstadoAutorizacion);

        // La constancia no tiene correo asociado: reenviar debe rechazarse.
        using (var alcance = Factory.Services.CreateScope())
        {
            var notificaciones = alcance.ServiceProvider.GetRequiredService<INotificacionService>();
            var reenvio = await notificaciones.ReenviarAsync(constancia.Id);

            Assert.False(reenvio.Exito);
            Assert.Contains("no tiene correo", reenvio.Mensaje, StringComparison.OrdinalIgnoreCase);
        }

        await IniciarSesionComoAdministradorAsync();

        var listado = WebUtility.HtmlDecode(
            await (await Client.GetAsync("/Notificaciones?Texto=992-BAJA-CAT"))
                .Content.ReadAsStringAsync());

        Assert.Contains("992-BAJA-CAT", listado, StringComparison.Ordinal);
        Assert.Contains("Sin correo", listado, StringComparison.Ordinal);
        Assert.Contains("Baja ejecutada", listado, StringComparison.Ordinal);
        Assert.Contains(CorreoJefe, listado, StringComparison.Ordinal);

        var detalle = WebUtility.HtmlDecode(
            await (await Client.GetAsync($"/Notificaciones/Detalle/{constancia.Id}"))
                .Content.ReadAsStringAsync());

        Assert.Contains("Constancia de baja", detalle, StringComparison.Ordinal);
        Assert.DoesNotContain("Reenviar correo", detalle, StringComparison.Ordinal);
        Assert.DoesNotContain("Mensaje enviado", detalle, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Crear_un_activo_ya_en_baja_tambien_deja_constancia()
    {
        using var alcance = Factory.Services.CreateScope();
        var servicio = alcance.ServiceProvider.GetRequiredService<IActivoService>();

        var resultado = await servicio.CrearAsync(
            new ActivoFormDto
            {
                Codigo = "990-ALTA-BAJA",
                CodigoInventario = "00990",
                DescripcionEquipo = "Equipo dado de alta en baja",
                CentroCostosDepartamento = "Enfermería",
                Ubicacion = "Piso 1",
                Marca = "Genérica",
                Estado = "Baja",
                Linea = "Equipo",
                Tipo = "Propio",
                Responsable = "María López",
                FechaFactura = null
            },
            [],
            rutaFacturaPdf: null);

        Assert.True(resultado.Exito, resultado.Mensaje);

        var constancia = await ConsultarDbAsync(async db =>
            await db.Notificaciones.AsNoTracking()
                .SingleOrDefaultAsync(n => n.CodigoActivo == "990-ALTA-BAJA"));

        Assert.NotNull(constancia);
        Assert.Equal(TiposNotificacion.Baja, constancia.Tipo);

        // Sin fecha de factura no hay fecha de fin de vida útil.
        Assert.Null(constancia.FechaFinVidaUtil);
    }

    [Fact]
    public async Task El_seed_crea_la_constancia_de_los_activos_dados_de_baja()
    {
        // Activos dados de baja antes de existir las constancias (p. ej. el 371):
        // el arranque debe completar sus registros para que aparezcan al buscar.
        await AgregarActivoAsync("991-BAJA-SEED", estado: "Baja");

        var configuration = Factory.Services.GetRequiredService<IConfiguration>();
        var logger = Factory.Services.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

        await DbSeeder.SeedAsync(Factory.Services, configuration, logger);

        var constancia = await ConsultarDbAsync(async db =>
            await db.Notificaciones.AsNoTracking()
                .SingleOrDefaultAsync(n => n.CodigoActivo == "991-BAJA-SEED"));

        Assert.NotNull(constancia);
        Assert.Equal(TiposNotificacion.Baja, constancia.Tipo);
        Assert.Equal(EstadosEnvioNotificacion.SinCorreo, constancia.EstadoEnvio);

        // Idempotente: reejecutar el seed no duplica la constancia.
        await DbSeeder.SeedAsync(Factory.Services, configuration, logger);

        var total = await ConsultarDbAsync(async db =>
            await db.Notificaciones.CountAsync(n => n.CodigoActivo == "991-BAJA-SEED"));

        Assert.Equal(1, total);
    }

    [Fact]
    public async Task Configuracion_de_notificaciones_se_abre_y_guarda_desde_el_modulo()
    {
        await IniciarSesionComoAdministradorAsync();

        var vista = await Client.GetAsync("/Notificaciones/Configuracion");
        var htmlVista = await vista.Content.ReadAsStringAsync();
        var textoVista = WebUtility.HtmlDecode(htmlVista);

        Assert.Equal(HttpStatusCode.OK, vista.StatusCode);
        Assert.Contains("Configuración de notificaciones", textoVista, StringComparison.Ordinal);
        Assert.Contains("Años de vida útil para alertas de baja", textoVista, StringComparison.Ordinal);

        var respuesta = await PostFormAsync(
            "/Notificaciones/Configuracion",
            new Dictionary<string, string?>
            {
                ["AniosVidaUtil"] = "7",
                ["EmailsNotificacionBajas"] = "jefe.area@hospitalbendana.com",
                ["EmailsEncargadoAf"] = "encargado.af@hospitalbendana.com"
            },
            "/Notificaciones/Configuracion");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);

        var guardado = await ConsultarDbAsync(db => Task.FromResult(
            db.ConfiguracionesGenerales.AsNoTracking()
                .Select(c => new
                {
                    c.AniosVidaUtil,
                    c.EmailsNotificacionBajas,
                    c.EmailsEncargadoAf
                })
                .Single()));

        Assert.Equal(7, guardado.AniosVidaUtil);
        Assert.Equal("jefe.area@hospitalbendana.com", guardado.EmailsNotificacionBajas);
        Assert.Equal("encargado.af@hospitalbendana.com", guardado.EmailsEncargadoAf);

        // La configuración general ya no ofrece estos ajustes.
        var general = await Client.GetAsync("/Configuracion");
        var htmlGeneral = WebUtility.HtmlDecode(await general.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, general.StatusCode);
        Assert.DoesNotContain("Años de vida útil para alertas", htmlGeneral, StringComparison.Ordinal);
        Assert.DoesNotContain("EmailsNotificacionBajas", htmlGeneral, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Configuracion_de_notificaciones_rechaza_valores_invalidos()
    {
        await IniciarSesionComoAdministradorAsync();

        var anios = await PostFormAsync(
            "/Notificaciones/Configuracion",
            new Dictionary<string, string?> { ["AniosVidaUtil"] = "0" },
            "/Notificaciones/Configuracion");

        var htmlAnios = WebUtility.HtmlDecode(await anios.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, anios.StatusCode);
        Assert.Contains("Los años de vida útil deben estar entre 1 y 100", htmlAnios, StringComparison.Ordinal);

        var correos = await PostFormAsync(
            "/Notificaciones/Configuracion",
            new Dictionary<string, string?>
            {
                ["AniosVidaUtil"] = "5",
                ["EmailsNotificacionBajas"] = "no-es-un-correo"
            },
            "/Notificaciones/Configuracion");

        var htmlCorreos = WebUtility.HtmlDecode(await correos.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, correos.StatusCode);
        Assert.Contains("jefes de área", htmlCorreos, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Consulta_puede_ver_pero_no_guardar_la_configuracion_de_notificaciones()
    {
        var consulta = await CrearUsuarioAsync(
            "consulta.config.notif@hospitalbendana.com",
            "Clave123!",
            debeCambiarPassword: false,
            RolesSistema.Consulta);

        await IniciarSesionAsync(consulta.Email!, "Clave123!");

        var vista = await Client.GetAsync("/Notificaciones/Configuracion");

        Assert.Equal(HttpStatusCode.OK, vista.StatusCode);

        var respuesta = await PostFormAsync(
            "/Notificaciones/Configuracion",
            new Dictionary<string, string?> { ["AniosVidaUtil"] = "9" },
            "/Notificaciones/Configuracion");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        Assert.Contains(
            "/Account/AccesoDenegado",
            respuesta.Headers.Location?.OriginalString ?? string.Empty,
            StringComparison.OrdinalIgnoreCase);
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

    private async Task AgregarActivoAsync(string codigo, string estado)
    {
        await ConsultarDbAsync(async dbContext =>
        {
            dbContext.Activos.Add(new Activo
            {
                Codigo = codigo,
                CodigoInventario = codigo,
                DescripcionEquipo = "Equipo de prueba",
                CentroCostosDepartamento = "Enfermería",
                Ubicacion = "Piso 1",
                Marca = "Genérica",
                Estado = estado,
                Linea = "Equipo",
                Tipo = "Propio",
                Responsable = "María López",
                FechaFactura = DateTime.UtcNow.Date.AddYears(-6)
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
