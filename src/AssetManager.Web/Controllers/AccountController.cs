using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using AssetManager.Application.Dtos.Auditoria;
using AssetManager.Application.Dtos.Cuenta;
using AssetManager.Application.Interfaces;
using AssetManager.Domain.Entities;
using AssetManager.Infrastructure.Data;
using AssetManager.Web.Extensions;
using AssetManager.Web.Security;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AssetManager.Web.Controllers;

public sealed class AccountController : Controller
{
    private const string MensajeCodigoEnviado =
        "Si la cuenta está desactivada por inactividad, enviamos un código de 6 dígitos al correo indicado.";

    private const string MensajeCodigoInvalido =
        "El código no es válido o expiró. Solicite uno nuevo.";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IAuditoriaService _auditoriaService;
    private readonly ApplicationDbContext _dbContext;
    private readonly IEmailSender _emailSender;
    private readonly IPasswordHasher<ApplicationUser> _passwordHasher;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AccountController> _logger;
    private readonly IValidator<LoginDto> _loginValidator;
    private readonly IValidator<CambiarPasswordDto> _cambiarPasswordValidator;
    private readonly IValidator<RecuperarPasswordDto> _recuperarPasswordValidator;
    private readonly IValidator<ResetPasswordDto> _resetPasswordValidator;
    private readonly IValidator<PrimerAccesoDto> _primerAccesoValidator;
    private readonly IValidator<SolicitarReactivacionDto> _solicitarReactivacionValidator;
    private readonly IValidator<ReactivarCuentaDto> _reactivarCuentaValidator;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IAuditoriaService auditoriaService,
        ApplicationDbContext dbContext,
        IEmailSender emailSender,
        IPasswordHasher<ApplicationUser> passwordHasher,
        IConfiguration configuration,
        ILogger<AccountController> logger,
        IValidator<LoginDto> loginValidator,
        IValidator<CambiarPasswordDto> cambiarPasswordValidator,
        IValidator<RecuperarPasswordDto> recuperarPasswordValidator,
        IValidator<ResetPasswordDto> resetPasswordValidator,
        IValidator<PrimerAccesoDto> primerAccesoValidator,
        IValidator<SolicitarReactivacionDto> solicitarReactivacionValidator,
        IValidator<ReactivarCuentaDto> reactivarCuentaValidator)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _auditoriaService = auditoriaService;
        _dbContext = dbContext;
        _emailSender = emailSender;
        _passwordHasher = passwordHasher;
        _configuration = configuration;
        _logger = logger;
        _loginValidator = loginValidator;
        _cambiarPasswordValidator = cambiarPasswordValidator;
        _recuperarPasswordValidator = recuperarPasswordValidator;
        _resetPasswordValidator = resetPasswordValidator;
        _primerAccesoValidator = primerAccesoValidator;
        _solicitarReactivacionValidator = solicitarReactivacionValidator;
        _reactivarCuentaValidator = reactivarCuentaValidator;
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return User.FindFirstValue(ClaimsApp.DebeCambiarPassword) == "true"
                ? RedirectToAction(nameof(CambiarPassword), new { returnUrl })
                : RedirectToAction("Index", "Home");
        }

        return View(new LoginDto { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> Login(
        LoginDto modelo,
        string? returnUrl = null,
        CancellationToken cancellationToken = default)
    {
        modelo.ReturnUrl = returnUrl ?? modelo.ReturnUrl;

        if (!await this.ValidarAsync(_loginValidator, modelo, cancellationToken))
        {
            return View(modelo);
        }

        var email = modelo.Email.Trim();
        var usuario = await _userManager.FindByEmailAsync(email);

        if (usuario is null)
        {
            await RegistrarLoginFallidoAsync(email, null, "Credenciales inválidas", cancellationToken);
            ModelState.AddModelError(string.Empty, "Correo electrónico o contraseña incorrectos.");
            return View(modelo);
        }

        if (!usuario.Activo)
        {
            await RegistrarLoginFallidoAsync(
                email,
                usuario.Id,
                "Intento de acceso con usuario desactivado",
                cancellationToken);

            if (usuario.DesactivadoPorInactividad)
            {
                ViewData["ReactivacionDisponible"] = true;
                ModelState.AddModelError(
                    string.Empty,
                    "La cuenta fue desactivada automáticamente por inactividad. " +
                    "Puede reactivarla con un código enviado a su correo electrónico.");
            }
            else
            {
                ModelState.AddModelError(
                    string.Empty,
                    "La cuenta está desactivada. Contacte al administrador del sistema.");
            }

            return View(modelo);
        }

        var resultado = await _signInManager.PasswordSignInAsync(
            usuario,
            modelo.Password,
            modelo.Recordarme,
            lockoutOnFailure: true);

        if (resultado.Succeeded)
        {
            // Se actualiza sin pasar por el interceptor para no generar un registro "Editar" en cada login.
            await _dbContext.Users
                .Where(u => u.Id == usuario.Id)
                .ExecuteUpdateAsync(
                    actualizacion => actualizacion.SetProperty(u => u.UltimoAcceso, DateTime.UtcNow),
                    cancellationToken);

            await _auditoriaService.RegistrarAsync(
                new RegistroAuditoria(
                    AccionesAuditoria.Login,
                    nameof(ApplicationUser),
                    usuario.Id,
                    Notas: "Inicio de sesión exitoso",
                    UsuarioId: usuario.Id,
                    UsuarioNombre: usuario.NombreCompleto),
                cancellationToken);

            if (usuario.DebeCambiarPassword)
            {
                return RedirectToAction(nameof(CambiarPassword), new { returnUrl });
            }

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        if (resultado.IsLockedOut)
        {
            await RegistrarLoginFallidoAsync(
                email,
                usuario.Id,
                "Cuenta bloqueada por intentos fallidos",
                cancellationToken);

            ModelState.AddModelError(
                string.Empty,
                "La cuenta está bloqueada temporalmente por demasiados intentos fallidos. " +
                "Intente más tarde o solicite el desbloqueo a un administrador.");
            return View(modelo);
        }

        if (resultado.IsNotAllowed)
        {
            await RegistrarLoginFallidoAsync(
                email,
                usuario.Id,
                "Inicio de sesión no permitido",
                cancellationToken);

            ModelState.AddModelError(string.Empty, "No está permitido iniciar sesión con esta cuenta.");
            return View(modelo);
        }

        await RegistrarLoginFallidoAsync(
            email,
            usuario.Id,
            "Contraseña incorrecta",
            cancellationToken);

        ModelState.AddModelError(string.Empty, "Correo electrónico o contraseña incorrectos.");
        return View(modelo);
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var usuarioId = _userManager.GetUserId(User);
        var nombre = User.FindFirstValue(ClaimsApp.NombreCompleto)
            ?? User.Identity?.Name
            ?? "Sistema";

        if (!string.IsNullOrWhiteSpace(usuarioId))
        {
            await _auditoriaService.RegistrarAsync(
                new RegistroAuditoria(
                    AccionesAuditoria.Logout,
                    nameof(ApplicationUser),
                    usuarioId,
                    Notas: "Cierre de sesión",
                    UsuarioId: usuarioId,
                    UsuarioNombre: nombre),
                cancellationToken);
        }

        await _signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [Authorize]
    [HttpGet]
    public IActionResult CambiarPassword(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new CambiarPasswordDto());
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> CambiarPassword(
        CambiarPasswordDto modelo,
        string? returnUrl = null,
        CancellationToken cancellationToken = default)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!await this.ValidarAsync(_cambiarPasswordValidator, modelo, cancellationToken))
        {
            return View(modelo);
        }

        var usuario = await _userManager.GetUserAsync(User);

        if (usuario is null)
        {
            return RedirectToAction(nameof(Login));
        }

        var resultado = await _userManager.ChangePasswordAsync(
            usuario,
            modelo.PasswordActual,
            modelo.PasswordNueva);

        if (!resultado.Succeeded)
        {
            foreach (var error in resultado.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(modelo);
        }

        usuario.DebeCambiarPassword = false;
        usuario.LockoutEnd = null;
        usuario.AccessFailedCount = 0;
        await _userManager.UpdateAsync(usuario);
        await _signInManager.RefreshSignInAsync(usuario);

        await _auditoriaService.RegistrarAsync(
            new RegistroAuditoria(
                AccionesAuditoria.Editar,
                nameof(ApplicationUser),
                usuario.Id,
                Notas: "Cambio de contraseña",
                UsuarioId: usuario.Id,
                UsuarioNombre: usuario.NombreCompleto),
            cancellationToken);

        TempData["Exito"] = "La contraseña se actualizó correctamente.";

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult RecuperarPassword()
    {
        return View(new RecuperarPasswordDto());
    }

    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> RecuperarPassword(
        RecuperarPasswordDto modelo,
        CancellationToken cancellationToken = default)
    {
        if (!await this.ValidarAsync(_recuperarPasswordValidator, modelo, cancellationToken))
        {
            return View(modelo);
        }

        var email = modelo.Email.Trim();
        var usuario = await _userManager.FindByEmailAsync(email);

        // Solo las cuentas activas reciben el enlace; las demás usan el flujo
        // de reactivación por inactividad o el de primer acceso.
        if (usuario is not null && usuario.Activo)
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(usuario);
            var enlace = Url.Action(
                nameof(ResetPassword),
                "Account",
                new { email = usuario.Email, token },
                Request.Scheme);

            if (string.IsNullOrWhiteSpace(enlace))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "No se pudo generar el enlace de recuperación. Intente nuevamente.");
                return View(modelo);
            }

            try
            {
                await _emailSender.EnviarAsync(
                    usuario.Email!,
                    "Recuperación de contraseña",
                    ConstruirCuerpoRecuperacion(enlace),
                    cancellationToken);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogError(ex, "No se pudo enviar el enlace de recuperación a {Email}.", email);
                ModelState.AddModelError(
                    string.Empty,
                    "No se pudo enviar el correo de recuperación. " +
                    "Intente nuevamente más tarde o contacte al administrador.");
                return View(modelo);
            }

            await _auditoriaService.RegistrarAsync(
                new RegistroAuditoria(
                    AccionesAuditoria.Editar,
                    nameof(ApplicationUser),
                    usuario.Id,
                    Notas: "Enlace de recuperación enviado al correo registrado",
                    UsuarioId: usuario.Id,
                    UsuarioNombre: usuario.NombreCompleto),
                cancellationToken);
        }

        ViewData["SolicitudProcesada"] = true;
        return View(new RecuperarPasswordDto());
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult ResetPassword(string? email, string? token)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token))
        {
            TempData["Error"] = "El enlace de recuperación no es válido o está incompleto.";
            return RedirectToAction(nameof(Login));
        }

        return View(new ResetPasswordDto { Email = email, Token = token });
    }

    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> ResetPassword(
        ResetPasswordDto modelo,
        CancellationToken cancellationToken = default)
    {
        if (!await this.ValidarAsync(_resetPasswordValidator, modelo, cancellationToken))
        {
            return View(modelo);
        }

        var usuario = await _userManager.FindByEmailAsync(modelo.Email.Trim());

        if (usuario is null)
        {
            ModelState.AddModelError(string.Empty, "El enlace de recuperación no es válido o expiró.");
            return View(modelo);
        }

        var resultado = await _userManager.ResetPasswordAsync(usuario, modelo.Token, modelo.Password);

        if (!resultado.Succeeded)
        {
            foreach (var error in resultado.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(modelo);
        }

        usuario.DebeCambiarPassword = false;
        usuario.LockoutEnd = null;
        usuario.AccessFailedCount = 0;
        await _userManager.UpdateAsync(usuario);

        await _auditoriaService.RegistrarAsync(
            new RegistroAuditoria(
                AccionesAuditoria.Editar,
                nameof(ApplicationUser),
                usuario.Id,
                Notas: "Contraseña restablecida mediante enlace de recuperación",
                UsuarioId: usuario.Id,
                UsuarioNombre: usuario.NombreCompleto),
            cancellationToken);

        TempData["Exito"] = "La contraseña se restableció correctamente. Ya puede iniciar sesión.";
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult PrimerAcceso()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new PrimerAccesoDto());
    }

    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> PrimerAcceso(
        PrimerAccesoDto modelo,
        CancellationToken cancellationToken = default)
    {
        if (!await this.ValidarAsync(_primerAccesoValidator, modelo, cancellationToken))
        {
            return View(modelo);
        }

        var usuario = await _userManager.FindByEmailAsync(modelo.Email.Trim());

        // Solo las cuentas creadas sin contraseña pueden definirla aquí.
        if (usuario is null
            || !usuario.Activo
            || !usuario.DebeCambiarPassword
            || await _userManager.HasPasswordAsync(usuario))
        {
            ModelState.AddModelError(
                string.Empty,
                "No hay una cuenta pendiente de primer acceso con ese correo electrónico. " +
                "Verifique el correo o solicite a un administrador el restablecimiento de la contraseña.");
            return View(modelo);
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(usuario);
        var resultado = await _userManager.ResetPasswordAsync(usuario, token, modelo.Password);

        if (!resultado.Succeeded)
        {
            foreach (var error in resultado.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(modelo);
        }

        usuario.DebeCambiarPassword = false;
        usuario.LockoutEnd = null;
        usuario.AccessFailedCount = 0;
        await _userManager.UpdateAsync(usuario);

        await _auditoriaService.RegistrarAsync(
            new RegistroAuditoria(
                AccionesAuditoria.Editar,
                nameof(ApplicationUser),
                usuario.Id,
                Notas: "Contraseña creada en el primer acceso",
                UsuarioId: usuario.Id,
                UsuarioNombre: usuario.NombreCompleto),
            cancellationToken);

        TempData["Exito"] = "Contraseña creada correctamente. Ya puede iniciar sesión.";
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult ReactivarCuenta(string? email = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new SolicitarReactivacionDto { Email = email ?? string.Empty });
    }

    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> ReactivarCuenta(
        SolicitarReactivacionDto modelo,
        CancellationToken cancellationToken = default)
    {
        if (!await this.ValidarAsync(_solicitarReactivacionValidator, modelo, cancellationToken))
        {
            return View(modelo);
        }

        var email = modelo.Email.Trim();
        var usuario = await _userManager.FindByEmailAsync(email);

        // Solo las cuentas desactivadas automáticamente por inactividad pueden reactivarse.
        if (usuario is not null && !usuario.Activo && usuario.DesactivadoPorInactividad)
        {
            var minutos = Math.Max(
                _configuration.GetValue("Seguridad:MinutosVigenciaCodigoReactivacion", 15),
                1);

            var codigo = RandomNumberGenerator
                .GetInt32(1_000_000)
                .ToString("D6", CultureInfo.InvariantCulture);

            usuario.CodigoReactivacionHash = _passwordHasher.HashPassword(usuario, codigo);
            usuario.CodigoReactivacionExpira = DateTime.UtcNow.AddMinutes(minutos);
            usuario.CodigoReactivacionIntentos = 0;

            var actualizacion = await _userManager.UpdateAsync(usuario);

            if (!actualizacion.Succeeded)
            {
                foreach (var error in actualizacion.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(modelo);
            }

            try
            {
                await _emailSender.EnviarAsync(
                    usuario.Email!,
                    "Código de reactivación de cuenta",
                    ConstruirCuerpoReactivacion(codigo, minutos),
                    cancellationToken);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogError(ex, "No se pudo enviar el código de reactivación a {Email}.", email);
                ModelState.AddModelError(
                    string.Empty,
                    "No se pudo enviar el código de reactivación. " +
                    "Intente nuevamente más tarde o contacte al administrador.");
                return View(modelo);
            }

            await _auditoriaService.RegistrarAsync(
                new RegistroAuditoria(
                    AccionesAuditoria.Editar,
                    nameof(ApplicationUser),
                    usuario.Id,
                    Notas: "Código de reactivación enviado al correo registrado",
                    UsuarioId: usuario.Id,
                    UsuarioNombre: usuario.NombreCompleto),
                cancellationToken);
        }

        TempData["Exito"] = MensajeCodigoEnviado;
        return RedirectToAction(nameof(ValidarReactivacion), new { email });
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult ValidarReactivacion(string? email = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            return RedirectToAction(nameof(ReactivarCuenta));
        }

        return View(new ReactivarCuentaDto { Email = email });
    }

    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> ValidarReactivacion(
        ReactivarCuentaDto modelo,
        CancellationToken cancellationToken = default)
    {
        if (!await this.ValidarAsync(_reactivarCuentaValidator, modelo, cancellationToken))
        {
            return View(modelo);
        }

        var usuario = await _userManager.FindByEmailAsync(modelo.Email.Trim());

        if (usuario is null
            || usuario.Activo
            || !usuario.DesactivadoPorInactividad
            || string.IsNullOrWhiteSpace(usuario.CodigoReactivacionHash)
            || usuario.CodigoReactivacionExpira is null
            || usuario.CodigoReactivacionExpira <= DateTime.UtcNow)
        {
            ModelState.AddModelError(string.Empty, MensajeCodigoInvalido);
            return View(modelo);
        }

        var maxIntentos = Math.Max(
            _configuration.GetValue("Seguridad:MaxIntentosCodigoReactivacion", 5),
            1);

        if (usuario.CodigoReactivacionIntentos >= maxIntentos)
        {
            ModelState.AddModelError(
                string.Empty,
                "Se superó el número de intentos permitidos. Solicite un nuevo código.");
            return View(modelo);
        }

        var verificacion = _passwordHasher.VerifyHashedPassword(
            usuario,
            usuario.CodigoReactivacionHash,
            modelo.Codigo.Trim());

        if (verificacion == PasswordVerificationResult.Failed)
        {
            usuario.CodigoReactivacionIntentos++;

            if (usuario.CodigoReactivacionIntentos >= maxIntentos)
            {
                usuario.CodigoReactivacionHash = null;
                usuario.CodigoReactivacionExpira = null;
            }

            await _userManager.UpdateAsync(usuario);
            ModelState.AddModelError(string.Empty, MensajeCodigoInvalido);
            return View(modelo);
        }

        var ahora = DateTime.UtcNow;

        usuario.Activo = true;
        usuario.DesactivadoPorInactividad = false;
        usuario.CodigoReactivacionHash = null;
        usuario.CodigoReactivacionExpira = null;
        usuario.CodigoReactivacionIntentos = 0;
        usuario.UltimoAcceso = ahora;
        usuario.LockoutEnd = null;
        usuario.AccessFailedCount = 0;
        usuario.SecurityStamp = Guid.NewGuid().ToString();

        var resultado = await _userManager.UpdateAsync(usuario);

        if (!resultado.Succeeded)
        {
            foreach (var error in resultado.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(modelo);
        }

        await _auditoriaService.RegistrarAsync(
            new RegistroAuditoria(
                AccionesAuditoria.Editar,
                nameof(ApplicationUser),
                usuario.Id,
                Notas: "Cuenta reactivada mediante código de verificación por correo",
                UsuarioId: usuario.Id,
                UsuarioNombre: usuario.NombreCompleto),
            cancellationToken);

        TempData["Exito"] = "La cuenta se reactivó correctamente. Ya puede iniciar sesión.";
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult AccesoDenegado()
    {
        return View();
    }

    private static string ConstruirCuerpoRecuperacion(string enlace) =>
        $"""
         <p>Recibimos una solicitud para restablecer su contraseña en AHISA-ACTIVOS.</p>
         <p>Para crear una nueva contraseña, haga clic en el siguiente enlace:</p>
         <p><a href="{enlace}">Restablecer mi contraseña</a></p>
         <p>El enlace vence en 24 horas. Si usted no solicitó el restablecimiento, ignore este mensaje.</p>
         """;

    private static string ConstruirCuerpoReactivacion(string codigo, int minutos) =>
        $"""
         <p>Recibimos una solicitud para reactivar su cuenta en AHISA-ACTIVOS.</p>
         <p>Su código de reactivación es:</p>
         <p style="font-size: 24px; font-weight: bold; letter-spacing: 4px;">{codigo}</p>
         <p>El código vence en {minutos} minutos. Si usted no solicitó la reactivación, ignore este mensaje.</p>
         """;

    private Task RegistrarLoginFallidoAsync(
        string email,
        string? usuarioId,
        string motivo,
        CancellationToken cancellationToken)
    {
        return _auditoriaService.RegistrarAsync(
            new RegistroAuditoria(
                AccionesAuditoria.LoginFallido,
                nameof(ApplicationUser),
                usuarioId,
                Notas: $"{motivo}. Correo: {email}",
                UsuarioId: usuarioId,
                UsuarioNombre: email),
            cancellationToken);
    }
}
