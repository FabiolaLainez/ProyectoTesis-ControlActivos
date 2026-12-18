using System.Globalization;
using AssetManager.Application.Common;
using AssetManager.Application.Validators;
using AssetManager.Domain.Entities;
using AssetManager.Infrastructure;
using AssetManager.Infrastructure.Data;
using AssetManager.Web.Binding;
using AssetManager.Web.Security;
using AssetManager.Web.Services;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

// La interfaz está en español, pero los valores numéricos y las fechas de los
// formularios se interpretan con formato invariante (punto decimal) para que
// los inputs HTML funcionen igual en cualquier equipo. El importe de la
// depreciación se captura con formato libre y lo normaliza su propio
// enlazador, porque en español la coma es el separador decimal.
var culturaNumerica = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentCulture = culturaNumerica;
CultureInfo.CurrentCulture = culturaNumerica;

var culturaInterfaz = CultureInfo.GetCultureInfo("es-HN");
CultureInfo.DefaultThreadCurrentUICulture = culturaInterfaz;
CultureInfo.CurrentUICulture = culturaInterfaz;

// ---------------------------------------------------------------------------
// Infraestructura: EF Core, Identity, servicios de aplicación y auditoría.
// ---------------------------------------------------------------------------
builder.Services.AddInfrastructure(builder.Configuration);

var maxIntentosFallidos = Math.Max(
    builder.Configuration.GetValue("Seguridad:MaxIntentosFallidos", 5),
    1);

var minutosBloqueo = Math.Max(
    builder.Configuration.GetValue("Seguridad:MinutosBloqueo", 15),
    1);

builder.Services
    .AddIdentity<ApplicationUser, Rol>(opciones =>
    {
        opciones.Password.RequiredLength = PoliticaPassword.LongitudMinima;
        opciones.Password.RequireUppercase = PoliticaPassword.RequiereMayuscula;
        opciones.Password.RequireLowercase = PoliticaPassword.RequiereMinuscula;
        opciones.Password.RequireDigit = PoliticaPassword.RequiereDigito;
        opciones.Password.RequireNonAlphanumeric = PoliticaPassword.RequiereCaracterEspecial;
        opciones.Password.RequiredUniqueChars = 1;

        opciones.User.RequireUniqueEmail = true;

        // Aplicación on-premise: no se exige confirmación por correo.
        opciones.SignIn.RequireConfirmedAccount = false;

        opciones.Lockout.AllowedForNewUsers = true;
        opciones.Lockout.MaxFailedAccessAttempts = maxIntentosFallidos;
        opciones.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(minutosBloqueo);
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.AddScoped<IUserClaimsPrincipalFactory<ApplicationUser>, ApplicationUserClaimsPrincipalFactory>();

// Si un administrador desactiva o cambia los roles de un usuario, su cookie se invalida en un máximo de 1 minuto.
builder.Services.Configure<SecurityStampValidatorOptions>(opciones =>
{
    opciones.ValidationInterval = TimeSpan.FromMinutes(1);
});

builder.Services.ConfigureApplicationCookie(opciones =>
{
    opciones.LoginPath = "/Account/Login";
    opciones.LogoutPath = "/Account/Logout";
    opciones.AccessDeniedPath = "/Account/AccesoDenegado";
    opciones.Cookie.Name = "AssetManager.Auth";
    opciones.Cookie.HttpOnly = true;
    opciones.Cookie.SameSite = SameSiteMode.Lax;
    opciones.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    opciones.ExpireTimeSpan = TimeSpan.FromHours(8);
    opciones.SlidingExpiration = true;
});

// Lista blanca de dominios de correo para el login y el resto de formularios de cuentas.
builder.Services.Configure<OpcionesDominiosCorreo>(opciones =>
    opciones.Dominios = builder.Configuration[OpcionesDominiosCorreo.Clave]
        ?? OpcionesDominiosCorreo.ValorPorDefecto);

builder.Services.AddValidatorsFromAssemblyContaining<LoginValidator>();
builder.Services.AddScoped<ForzarCambioPasswordFilter>();
builder.Services.AddSingleton<ArchivoImagenService>();
builder.Services.AddSingleton<CodigoBarraService>();

builder.Services.AddControllersWithViews(opciones =>
{
    // El valor de adquisición admite «10,000.50» o «10.000,50».
    opciones.ModelBinderProviders.Insert(0, new DecimalNormalizadoModelBinderProvider());

    // Todos los POST requieren token antiforgery.
    opciones.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    opciones.Filters.Add<ForzarCambioPasswordFilter>();
});

var app = builder.Build();

// ---------------------------------------------------------------------------
// Configuración obligatoria de correos: los valores no tienen respaldo en el
// código, así que si falta una clave la app no arranca (evita enviar desde una
// dirección vacía o crear un administrador con un correo inventado).
// ---------------------------------------------------------------------------
if (string.IsNullOrWhiteSpace(app.Configuration["Email:Remitente"]))
{
    throw new InvalidOperationException(
        "Falta la clave 'Email:Remitente' en la configuración (appsettings.json).");
}

if (string.IsNullOrWhiteSpace(app.Configuration["Seed:AdminEmail"]))
{
    throw new InvalidOperationException(
        "Falta la clave 'Seed:AdminEmail' en la configuración (appsettings.json).");
}

// ---------------------------------------------------------------------------
// Pipeline HTTP.
// ---------------------------------------------------------------------------
app.UseExceptionHandler("/Home/Error");
app.UseStatusCodePagesWithReExecute("/Home/Error", "?statusCode={0}");

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// ---------------------------------------------------------------------------
// Migración/creación de la base de datos y seed inicial.
// ---------------------------------------------------------------------------
await DbSeeder.SeedAsync(app.Services, builder.Configuration, app.Logger);

await app.RunAsync();

public partial class Program
{
}
