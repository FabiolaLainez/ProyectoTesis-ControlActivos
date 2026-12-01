using System.Net;
using System.Text.RegularExpressions;
using AssetManager.Domain.Entities;
using AssetManager.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssetManager.IntegrationTests.Infrastructure;

/// <summary>
/// Base para las pruebas de integración: cliente HTTP, antiforgery y utilidades de datos.
/// </summary>
public abstract class IntegrationTestBase : IAsyncLifetime
{
    private readonly List<string> _directoriosTemporales = [];

    protected AssetManagerWebApplicationFactory Factory { get; private set; } = null!;

    protected HttpClient Client { get; private set; } = null!;

    public virtual Task InitializeAsync()
    {
        Factory = new AssetManagerWebApplicationFactory();
        Client = Factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        return Task.CompletedTask;
    }

    public virtual async Task DisposeAsync()
    {
        Client.Dispose();
        await Factory.DisposeAsync();

        foreach (var directorio in _directoriosTemporales.Where(Directory.Exists))
        {
            try
            {
                Directory.Delete(directorio, recursive: true);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }

    protected async Task<HttpResponseMessage> IniciarSesionAsync(string email, string password)
    {
        var respuesta = await PostFormAsync(
            "/Account/Login",
            new Dictionary<string, string?>
            {
                ["Email"] = email,
                ["Password"] = password
            },
            "/Account/Login");

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        return respuesta;
    }

    protected async Task<HttpResponseMessage> PostFormAsync(
        string ruta,
        IEnumerable<KeyValuePair<string, string?>> campos,
        string? rutaToken = null)
    {
        var token = await ObtenerTokenAntiforgeryAsync(rutaToken ?? ruta);

        var datos = campos
            .Where(campo => campo.Value is not null)
            .Select(campo => new KeyValuePair<string, string>(campo.Key, campo.Value!))
            .ToList();

        datos.Add(new KeyValuePair<string, string>("__RequestVerificationToken", token));

        return await Client.PostAsync(ruta, new FormUrlEncodedContent(datos));
    }

    protected async Task<string> ObtenerTokenAntiforgeryAsync(string ruta)
    {
        using var respuesta = await Client.GetAsync(ruta);
        respuesta.EnsureSuccessStatusCode();

        var html = await respuesta.Content.ReadAsStringAsync();
        return ExtraerTokenAntiforgery(html);
    }

    protected async Task<ApplicationUser> CrearUsuarioAsync(
        string email,
        string password,
        bool debeCambiarPassword = false,
        params string[] roles)
    {
        using var alcance = Factory.Services.CreateScope();
        var userManager = alcance.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var usuario = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            NombreCompleto = $"Usuario {email.Split('@')[0]}",
            Activo = true,
            FechaCreacion = DateTime.UtcNow,
            DebeCambiarPassword = debeCambiarPassword,
            LockoutEnabled = true
        };

        var creacion = await userManager.CreateAsync(usuario, password);
        Assert.True(creacion.Succeeded, DescribirErrores(creacion));

        if (roles.Length > 0)
        {
            var asignacion = await userManager.AddToRolesAsync(usuario, roles);
            Assert.True(asignacion.Succeeded, DescribirErrores(asignacion));
        }

        return usuario;
    }

    protected async Task<Rol> CrearRolAsync(string nombre)
    {
        using var alcance = Factory.Services.CreateScope();
        var roleManager = alcance.ServiceProvider.GetRequiredService<RoleManager<Rol>>();

        var rol = new Rol(nombre);
        var resultado = await roleManager.CreateAsync(rol);
        Assert.True(resultado.Succeeded, DescribirErrores(resultado));

        return rol;
    }

    protected async Task<ApplicationUser> ObtenerUsuarioAsync(string email)
    {
        using var alcance = Factory.Services.CreateScope();
        var userManager = alcance.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        return await userManager.FindByEmailAsync(email)
            ?? throw new InvalidOperationException($"No existe el usuario '{email}'.");
    }

    protected async Task<T> ConsultarDbAsync<T>(Func<ApplicationDbContext, Task<T>> consulta)
    {
        using var alcance = Factory.Services.CreateScope();
        var dbContext = alcance.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        return await consulta(dbContext);
    }

    protected string CrearDirectorioTemporal()
    {
        var ruta = Path.Combine(
            Path.GetTempPath(),
            "AssetManagerIntegrationTests",
            "imagenes",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(ruta);
        _directoriosTemporales.Add(ruta);

        return ruta;
    }

    private static string ExtraerTokenAntiforgery(string html)
    {
        var etiqueta = Regex.Match(
            html,
            "<input[^>]*name=\"__RequestVerificationToken\"[^>]*>",
            RegexOptions.IgnoreCase);

        if (!etiqueta.Success)
        {
            throw new InvalidOperationException(
                "No se encontró el campo oculto '__RequestVerificationToken' en la respuesta HTML.");
        }

        var valor = Regex.Match(
            etiqueta.Value,
            "value=\"([^\"]*)\"",
            RegexOptions.IgnoreCase);

        if (!valor.Success || string.IsNullOrWhiteSpace(valor.Groups[1].Value))
        {
            throw new InvalidOperationException(
                "El campo '__RequestVerificationToken' no contiene un valor válido.");
        }

        return WebUtility.HtmlDecode(valor.Groups[1].Value);
    }

    private static string DescribirErrores(IdentityResult resultado) =>
        string.Join("; ", resultado.Errors.Select(error => error.Description));
}
