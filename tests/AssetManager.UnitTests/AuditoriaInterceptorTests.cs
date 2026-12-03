using AssetManager.Application.Interfaces;
using AssetManager.Domain.Entities;
using AssetManager.Infrastructure.Data;
using AssetManager.Infrastructure.Data.Interceptors;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AssetManager.UnitTests;

public sealed class AuditoriaInterceptorTests
{
    [Fact]
    public async Task Registra_datos_antes_y_despues_en_creacion_y_edicion()
    {
        await using var conexion = new SqliteConnection("Data Source=:memory:");
        await conexion.OpenAsync();

        var interceptor = new AuditoriaInterceptor(new CurrentUserFalso());
        var opciones = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(conexion)
            .AddInterceptors(interceptor)
            .Options;

        await using var contexto = new ApplicationDbContext(opciones);
        await contexto.Database.EnsureCreatedAsync();

        contexto.ConfiguracionesGenerales.Add(new ConfiguracionGeneral
        {
            Id = ConfiguracionGeneral.IdUnico,
            NombreEmpresa = "Empresa A",
            ImagenesPath = @"C:\Fotos",
            FechaModificacion = DateTime.UtcNow
        });

        await contexto.SaveChangesAsync();
        contexto.ChangeTracker.Clear();

        var creacion = await contexto.AuditoriaLogs
            .AsNoTracking()
            .SingleAsync(log => log.Accion == AccionesAuditoria.Crear);

        Assert.Equal(nameof(ConfiguracionGeneral), creacion.Entidad);
        Assert.Equal("1", creacion.EntidadId);
        Assert.Null(creacion.DatosAntes);
        Assert.Contains("Empresa A", creacion.DatosDespues);
        Assert.Equal("usuario-prueba", creacion.UsuarioId);
        Assert.Equal("Usuario de Prueba", creacion.UsuarioNombre);
        Assert.Equal("10.0.0.5", creacion.Ip);

        var configuracion = await contexto.ConfiguracionesGenerales
            .SingleAsync(c => c.Id == ConfiguracionGeneral.IdUnico);

        configuracion.NombreEmpresa = "Empresa B";
        configuracion.FechaModificacion = DateTime.UtcNow.AddMinutes(1);

        await contexto.SaveChangesAsync();
        contexto.ChangeTracker.Clear();

        var edicion = await contexto.AuditoriaLogs
            .AsNoTracking()
            .SingleAsync(log => log.Accion == AccionesAuditoria.Editar);

        Assert.Equal(nameof(ConfiguracionGeneral), edicion.Entidad);
        Assert.Equal("1", edicion.EntidadId);
        Assert.Contains("Empresa A", edicion.DatosAntes);
        Assert.Contains("Empresa B", edicion.DatosDespues);
    }

    [Fact]
    public async Task No_registra_campos_sensibles_del_usuario()
    {
        await using var conexion = new SqliteConnection("Data Source=:memory:");
        await conexion.OpenAsync();

        var interceptor = new AuditoriaInterceptor(new CurrentUserFalso());
        var opciones = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(conexion)
            .AddInterceptors(interceptor)
            .Options;

        await using var contexto = new ApplicationDbContext(opciones);
        await contexto.Database.EnsureCreatedAsync();

        contexto.Users.Add(new ApplicationUser
        {
            Id = "usuario-auditado",
            UserName = "auditado@hospitalbendana.com",
            NormalizedUserName = "AUDITADO@EMPRESA.LOCAL",
            Email = "auditado@hospitalbendana.com",
            NormalizedEmail = "AUDITADO@EMPRESA.LOCAL",
            NombreCompleto = "Usuario Auditado",
            PasswordHash = "hash-secreto",
            SecurityStamp = "stamp-secreto",
            FechaCreacion = DateTime.UtcNow
        });

        await contexto.SaveChangesAsync();
        contexto.ChangeTracker.Clear();

        var log = await contexto.AuditoriaLogs
            .AsNoTracking()
            .SingleAsync(registro => registro.Entidad == nameof(ApplicationUser));

        Assert.Contains("Usuario Auditado", log.DatosDespues);
        Assert.DoesNotContain("hash-secreto", log.DatosDespues);
        Assert.DoesNotContain("stamp-secreto", log.DatosDespues);
    }

    [Fact]
    public async Task Registra_el_id_real_para_claves_generadas_por_la_base()
    {
        await using var conexion = new SqliteConnection("Data Source=:memory:");
        await conexion.OpenAsync();

        var interceptor = new AuditoriaInterceptor(new CurrentUserFalso());
        var opciones = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(conexion)
            .AddInterceptors(interceptor)
            .Options;

        await using var contexto = new ApplicationDbContext(opciones);
        await contexto.Database.EnsureCreatedAsync();

        var activo = new Activo
        {
            Codigo = "900",
            CodigoInventario = "00900",
            DescripcionEquipo = "Activo de prueba",
            CentroCostosDepartamento = "Administración",
            Ubicacion = "Piso 1",
            Marca = "Philips",
            Estado = "Operativo",
            Linea = "Mobiliario y equipo de oficina",
            Tipo = "Propio",
            Responsable = "María López"
        };

        contexto.Activos.Add(activo);
        await contexto.SaveChangesAsync();

        var idReal = activo.Id;
        contexto.ChangeTracker.Clear();

        var creacion = await contexto.AuditoriaLogs
            .AsNoTracking()
            .SingleAsync(log => log.Entidad == nameof(Activo));

        Assert.True(idReal > 0);
        Assert.Equal(idReal.ToString(), creacion.EntidadId);
        Assert.Equal(AccionesAuditoria.Crear, creacion.Accion);
        Assert.Contains("Activo de prueba", creacion.DatosDespues);
    }

    private sealed class CurrentUserFalso : ICurrentUserService
    {
        public string? UsuarioId => "usuario-prueba";

        public string? Nombre => "Usuario de Prueba";

        public string? Ip => "10.0.0.5";

        public bool EstaAutenticado => true;
    }
}
