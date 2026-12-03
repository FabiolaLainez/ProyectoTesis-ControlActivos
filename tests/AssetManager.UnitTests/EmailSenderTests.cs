using AssetManager.Domain.Entities;
using AssetManager.Infrastructure.Configuration;
using AssetManager.Infrastructure.Data;
using AssetManager.Infrastructure.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace AssetManager.UnitTests;

public sealed class EmailSenderTests
{
    [Fact]
    public async Task La_contraseña_se_lee_de_la_base_de_datos()
    {
        await using var conexion = new SqliteConnection("Data Source=:memory:");
        await conexion.OpenAsync();

        var opciones = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(conexion)
            .Options;

        await using var contexto = new ApplicationDbContext(opciones);
        await contexto.Database.EnsureCreatedAsync();

        contexto.CredencialesSmtp.Add(new CredencialSmtp
        {
            Id = CredencialSmtp.IdUnico,
            Password = "secreto-de-la-base"
        });

        await contexto.SaveChangesAsync();

        var remitente = CrearRemitente(
            new EmailOptions { Password = "secreto-del-archivo" },
            Path.GetTempPath(),
            contexto);

        // La base de datos gana sobre appsettings.
        Assert.Equal("secreto-de-la-base", await remitente.ObtenerPasswordAsync());
    }

    [Fact]
    public async Task Sin_fila_en_la_base_usa_la_password_de_appsettings()
    {
        await using var conexion = new SqliteConnection("Data Source=:memory:");
        await conexion.OpenAsync();

        var opciones = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(conexion)
            .Options;

        await using var contexto = new ApplicationDbContext(opciones);
        await contexto.Database.EnsureCreatedAsync();

        var remitente = CrearRemitente(
            new EmailOptions { Password = "secreto-del-archivo" },
            Path.GetTempPath(),
            contexto);

        Assert.Equal("secreto-del-archivo", await remitente.ObtenerPasswordAsync());
    }

    [Fact]
    public async Task Sin_contexto_de_base_usa_la_password_de_appsettings()
    {
        var remitente = CrearRemitente(
            new EmailOptions { Password = "secreto-del-archivo" },
            Path.GetTempPath());

        Assert.Equal("secreto-del-archivo", await remitente.ObtenerPasswordAsync());
    }

    [Fact]
    public async Task Sin_smtp_guarda_el_correo_en_la_carpeta_local()
    {
        var directorio = CrearDirectorioTemporal();

        try
        {
            var remitente = CrearRemitente(
                new EmailOptions
                {
                    Host = null,
                    CarpetaLocal = "correos",
                    Remitente = "no-responder@hospitalbendana.com",
                    NombreRemitente = "AHISA-ACTIVOS"
                },
                directorio);

            await remitente.EnviarAsync(
                "usuario@hospitalbendana.com",
                "Código de reactivación de cuenta",
                "<p>123456</p>");

            var archivos = Directory.GetFiles(Path.Combine(directorio, "correos"), "*.eml");

            Assert.Single(archivos);

            var contenido = await File.ReadAllTextAsync(archivos[0]);
            Assert.Contains("usuario@hospitalbendana.com", contenido, StringComparison.Ordinal);
            Assert.Contains("123456", contenido, StringComparison.Ordinal);
        }
        finally
        {
            EliminarDirectorio(directorio);
        }
    }

    [Fact]
    public async Task Proveedor_archivo_usa_la_carpeta_local_aunque_haya_host_smtp()
    {
        var directorio = CrearDirectorioTemporal();

        try
        {
            var remitente = CrearRemitente(
                new EmailOptions
                {
                    Proveedor = EmailOptions.ProveedorArchivo,
                    Host = "smtp.ejemplo.local",
                    CarpetaLocal = "correos"
                },
                directorio);

            await remitente.EnviarAsync(
                "usuario@hospitalbendana.com",
                "Código de reactivación de cuenta",
                "<p>654321</p>");

            var archivos = Directory.GetFiles(Path.Combine(directorio, "correos"), "*.eml");
            Assert.Single(archivos);
        }
        finally
        {
            EliminarDirectorio(directorio);
        }
    }

    [Fact]
    public async Task Proveedor_smtp_sin_host_lanza_error_de_configuracion()
    {
        var directorio = CrearDirectorioTemporal();

        try
        {
            var remitente = CrearRemitente(
                new EmailOptions
                {
                    Proveedor = EmailOptions.ProveedorSmtp,
                    Host = null,
                    CarpetaLocal = "correos"
                },
                directorio);

            var excepcion = await Assert.ThrowsAsync<InvalidOperationException>(
                () => remitente.EnviarAsync(
                    "usuario@hospitalbendana.com",
                    "Código de reactivación de cuenta",
                    "<p>123456</p>"));

            Assert.Contains("Email:Host", excepcion.Message, StringComparison.Ordinal);
            Assert.False(Directory.Exists(Path.Combine(directorio, "correos")));
        }
        finally
        {
            EliminarDirectorio(directorio);
        }
    }

    [Fact]
    public async Task Proveedor_desconocido_lanza_error_de_configuracion()
    {
        var directorio = CrearDirectorioTemporal();

        try
        {
            var remitente = CrearRemitente(
                new EmailOptions
                {
                    Proveedor = "CorreoNoDefinido",
                    Host = "smtp.ejemplo.local",
                    CarpetaLocal = "correos"
                },
                directorio);

            var excepcion = await Assert.ThrowsAsync<InvalidOperationException>(
                () => remitente.EnviarAsync(
                    "usuario@hospitalbendana.com",
                    "Código de reactivación de cuenta",
                    "<p>123456</p>"));

            Assert.Contains("Email:Proveedor", excepcion.Message, StringComparison.Ordinal);
        }
        finally
        {
            EliminarDirectorio(directorio);
        }
    }

    private static string CrearDirectorioTemporal()
    {
        var directorio = Path.Combine(
            Path.GetTempPath(),
            "AssetManagerUnitTests",
            "correos",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(directorio);
        return directorio;
    }

    private static void EliminarDirectorio(string directorio)
    {
        if (Directory.Exists(directorio))
        {
            Directory.Delete(directorio, recursive: true);
        }
    }

    private static EmailSender CrearRemitente(
        EmailOptions opciones,
        string directorio,
        ApplicationDbContext? contexto = null)
    {
        var entorno = new Mock<IHostEnvironment>();
        entorno.SetupGet(e => e.ContentRootPath).Returns(directorio);

        return new EmailSender(
            Options.Create(opciones),
            entorno.Object,
            NullLogger<EmailSender>.Instance,
            contexto);
    }
}
