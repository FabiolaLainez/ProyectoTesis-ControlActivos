using AssetManager.Application.Common;
using AssetManager.Application.Dtos.Auditoria;
using AssetManager.Application.Interfaces;
using AssetManager.Domain.Entities;
using AssetManager.Domain.Security;
using AssetManager.Infrastructure.Data;
using AssetManager.Infrastructure.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace AssetManager.UnitTests;

public sealed class NotificacionServiceTests : IAsyncLifetime
{
    private readonly SqliteConnection _conexion = new("Data Source=:memory:");
    private readonly ApplicationDbContext _dbContext;
    private readonly EmailSenderFalso _email = new();
    private readonly AuditoriaFalso _auditoria = new();
    private readonly NotificacionService _servicio;

    public NotificacionServiceTests()
    {
        _conexion.Open();

        var opciones = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_conexion)
            .Options;

        _dbContext = new ApplicationDbContext(opciones);
        _dbContext.Database.EnsureCreated();

        var configuracion = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Notificaciones:UrlBase"] = "http://localhost:5000"
            })
            .Build();

        _servicio = new NotificacionService(
            _dbContext,
            _email,
            _auditoria,
            configuracion,
            NullLogger<NotificacionService>.Instance);
    }

    public Task DisposeAsync()
    {
        _dbContext.Dispose();
        return _conexion.DisposeAsync().AsTask();
    }

    public Task InitializeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Genera_alerta_para_activo_cerca_del_fin_y_envia_el_correo()
    {
        Configurar(destinatarios: "jefe@hospitalbendana.com; af@hospitalbendana.com");
        AgregarActivo("EQ-001", DateTime.UtcNow.Date.AddYears(-5).AddDays(10), "Operativo");

        var generadas = await _servicio.GenerarAlertasVidaUtilAsync();

        Assert.Equal(1, generadas);

        var notificacion = await _dbContext.Notificaciones.AsNoTracking().SingleAsync();

        Assert.Equal(TiposNotificacion.FinVidaUtil, notificacion.Tipo);
        Assert.Equal(EstadosEnvioNotificacion.Enviada, notificacion.EstadoEnvio);
        Assert.Equal("EQ-001", notificacion.CodigoActivo);
        Assert.Equal(1, notificacion.Intentos);
        Assert.NotNull(notificacion.FechaEnvio);
        Assert.Null(notificacion.ErrorEnvio);

        Assert.Equal(2, _email.Mensajes.Count);
        Assert.Contains(_email.Mensajes, m => m.Destinatario == "jefe@hospitalbendana.com");
        Assert.Contains(_email.Mensajes, m => m.Destinatario == "af@hospitalbendana.com");
        Assert.Contains(_email.Mensajes, m => m.Asunto.Contains("EQ-001", StringComparison.Ordinal));
    }

    [Fact]
    public async Task No_vuelve_a_alertar_por_un_activo_ya_notificado()
    {
        Configurar(destinatarios: "af@hospitalbendana.com");
        AgregarActivo("EQ-002", DateTime.UtcNow.Date.AddYears(-5), "Operativo");

        Assert.Equal(1, await _servicio.GenerarAlertasVidaUtilAsync());
        Assert.Equal(0, await _servicio.GenerarAlertasVidaUtilAsync());
        Assert.Single(await _dbContext.Notificaciones.AsNoTracking().ToListAsync());
        Assert.Single(_email.Mensajes);
    }

    [Fact]
    public async Task Ignora_activos_futuros_dados_de_baja_o_sin_fecha_de_factura()
    {
        Configurar(destinatarios: "af@hospitalbendana.com");

        // Todavía le faltan más de 30 días.
        AgregarActivo("EQ-FUTURO", DateTime.UtcNow.Date.AddYears(-1), "Operativo");
        // Ya se dio de baja.
        AgregarActivo("EQ-BAJA", DateTime.UtcNow.Date.AddYears(-5), "Baja");
        // Sin fecha de factura no se puede calcular.
        AgregarActivo("EQ-SIN-FACTURA", fechaFactura: null, "Operativo");

        var generadas = await _servicio.GenerarAlertasVidaUtilAsync();

        Assert.Equal(0, generadas);
        Assert.Empty(await _dbContext.Notificaciones.AsNoTracking().ToListAsync());
        Assert.Empty(_email.Mensajes);
    }

    [Fact]
    public async Task Sin_destinatarios_queda_en_error_y_se_reenvia_tras_configurarlos()
    {
        Configurar(destinatarios: null);
        AgregarActivo("EQ-003", DateTime.UtcNow.Date.AddYears(-5), "Operativo");

        var generadas = await _servicio.GenerarAlertasVidaUtilAsync();

        Assert.Equal(1, generadas);

        var notificacion = await _dbContext.Notificaciones.AsNoTracking().SingleAsync();

        Assert.Equal(EstadosEnvioNotificacion.Error, notificacion.EstadoEnvio);
        Assert.Contains("destinatarios", notificacion.ErrorEnvio, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(_email.Mensajes);

        Configurar(destinatarios: "af@hospitalbendana.com");
        var reenvio = await _servicio.ReenviarAsync(notificacion.Id);

        Assert.True(reenvio.Exito);

        notificacion = await _dbContext.Notificaciones.AsNoTracking().SingleAsync();

        Assert.Equal(EstadosEnvioNotificacion.Enviada, notificacion.EstadoEnvio);
        Assert.Equal(2, notificacion.Intentos);
        Assert.Single(_email.Mensajes);
        Assert.Equal("af@hospitalbendana.com", _email.Mensajes[0].Destinatario);
    }

    [Fact]
    public async Task El_correo_generado_enlaza_a_la_notificacion_real()
    {
        Configurar(destinatarios: "jefe@hospitalbendana.com");
        AgregarActivo("EQ-LINK", DateTime.UtcNow.Date.AddYears(-5), "Operativo");

        await _servicio.GenerarAlertasVidaUtilAsync();

        var notificacion = await _dbContext.Notificaciones.AsNoTracking().SingleAsync();
        var cuerpo = notificacion.CuerpoHtml;

        // Regresión: el enlace del correo nunca debe quedar en Detalle/0
        // (el Id no existía al construir el cuerpo).
        Assert.True(notificacion.Id > 0);
        Assert.Contains($"/Notificaciones/Detalle/{notificacion.Id}", cuerpo, StringComparison.Ordinal);
        Assert.DoesNotContain("/Notificaciones/Detalle/0", cuerpo, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Tras_aprobar_el_jefe_el_mensaje_pide_revisar_y_realizar_baja()
    {
        Configurar(destinatarios: "jefe@hospitalbendana.com");
        AgregarActivo("EQ-ETAPA2", DateTime.UtcNow.Date.AddYears(-5), "Operativo");

        await _servicio.GenerarAlertasVidaUtilAsync();

        var notificacion = await _dbContext.Notificaciones.AsNoTracking().SingleAsync();

        // Etapa1 (jefe): el botón invita a autorizar.
        Assert.Contains(
            "Revisar y autorizar la baja",
            notificacion.CuerpoHtml,
            StringComparison.Ordinal);

        var resultado = await _servicio.AutorizarAsync(
            notificacion.Id,
            "Jefe de Prueba",
            new[] { RolesSistema.JefeDepartamento });

        Assert.True(resultado.Exito, resultado.Mensaje);

        var aprobada = await _dbContext.Notificaciones.AsNoTracking().SingleAsync();
        Assert.Equal(EstadosAutorizacion.PendienteEncargado, aprobada.EstadoAutorizacion);

        // Etapa2 (encargado): el botón invita a revisar y realizar la baja.
        Assert.Contains(
            "Revisar y realizar baja",
            aprobada.CuerpoHtml,
            StringComparison.Ordinal);
        Assert.DoesNotContain(
            "Revisar y autorizar la baja",
            aprobada.CuerpoHtml,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task Reenviar_usa_los_correos_actuales_de_configuracion()
    {
        Configurar(destinatarios: "jefe@hospitalbendana.com; af@hospitalbendana.com");
        AgregarActivo("EQ-004", DateTime.UtcNow.Date.AddYears(-5), "Operativo");
        await _servicio.GenerarAlertasVidaUtilAsync();

        // Si la lista de jefes cambia, el reenvío usa los correos actuales.
        Configurar(destinatarios: "nuevo.jefe@hospitalbendana.com");
        var reenvio = await _servicio.ReenviarAsync(1);

        Assert.True(reenvio.Exito);
        Assert.Equal(3, _email.Mensajes.Count);
        Assert.Equal("nuevo.jefe@hospitalbendana.com", _email.Mensajes[2].Destinatario);
    }

    [Fact]
    public async Task Reenviar_con_id_inexistente_devuelve_error()
    {
        var resultado = await _servicio.ReenviarAsync(999);

        Assert.False(resultado.Exito);
        Assert.Contains("no existe", resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task El_listado_filtra_por_estado_y_texto()
    {
        Configurar(destinatarios: "af@hospitalbendana.com");
        AgregarActivo("EQ-100", DateTime.UtcNow.Date.AddYears(-5), "Operativo");
        AgregarActivo("EQ-200", DateTime.UtcNow.Date.AddYears(-1), "Operativo");
        await _servicio.GenerarAlertasVidaUtilAsync();

        var porEstado = await _servicio.BuscarAsync(new()
        {
            EstadoEnvio = EstadosEnvioNotificacion.Enviada
        });

        Assert.Single(porEstado.Items);
        Assert.Equal("EQ-100", porEstado.Items[0].CodigoActivo);

        var porTexto = await _servicio.BuscarAsync(new() { Texto = "EQ-200" });

        Assert.Empty(porTexto.Items);
    }

    private void Configurar(string? destinatarios)
    {
        // Sin AsNoTracking: la instancia debe quedar rastreada para que
        // SaveChanges persista la actualización de los correos.
        var configuracion = _dbContext.ConfiguracionesGenerales
            .FirstOrDefault(c => c.Id == ConfiguracionGeneral.IdUnico);

        if (configuracion is null)
        {
            configuracion = new ConfiguracionGeneral
            {
                Id = ConfiguracionGeneral.IdUnico,
                NombreEmpresa = "Hospital Bendaña",
                ImagenesPath = @"C:\Fotos"
            };
            _dbContext.ConfiguracionesGenerales.Add(configuracion);
        }

        configuracion.EmailsNotificacionBajas = destinatarios;
        _dbContext.SaveChanges();
        _dbContext.ChangeTracker.Clear();
    }

    private void AgregarActivo(string codigo, DateTime? fechaFactura, string estado)
    {
        _dbContext.Activos.Add(new Activo
        {
            Codigo = codigo,
            CodigoInventario = codigo,
            DescripcionEquipo = $"Equipo {codigo}",
            CentroCostosDepartamento = "Enfermería",
            Ubicacion = "Piso 1",
            Marca = "Genérica",
            Estado = estado,
            Linea = "Equipo",
            Tipo = "Propio",
            Responsable = "María López",
            FechaFactura = fechaFactura
        });

        _dbContext.SaveChanges();
        _dbContext.ChangeTracker.Clear();
    }

    private sealed class AuditoriaFalso : IAuditoriaService
    {
        public List<RegistroAuditoria> Registros { get; } = [];

        public Task RegistrarAsync(
            RegistroAuditoria registro,
            CancellationToken cancellationToken = default)
        {
            Registros.Add(registro);
            return Task.CompletedTask;
        }

        public Task<PagedResult<AuditoriaListadoDto>> BuscarAsync(
            AuditoriaFiltro filtro,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<AuditoriaOpcionesFiltroDto> ObtenerOpcionesAsync(
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class EmailSenderFalso : IEmailSender
    {
        public List<(string Destinatario, string Asunto, string CuerpoHtml)> Mensajes { get; } = [];

        public Task EnviarAsync(
            string destinatario,
            string asunto,
            string cuerpoHtml,
            CancellationToken cancellationToken = default)
        {
            Mensajes.Add((destinatario, asunto, cuerpoHtml));
            return Task.CompletedTask;
        }
    }
}
