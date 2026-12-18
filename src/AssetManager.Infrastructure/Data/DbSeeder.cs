using AssetManager.Application.Common;
using AssetManager.Application.Interfaces;
using AssetManager.Domain.Entities;
using AssetManager.Domain.Security;
using AssetManager.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AssetManager.Infrastructure.Data;

public static class DbSeeder
{
    public const string PasswordAdministradorPredeterminada = "Admin123!";

    public static async Task SeedAsync(
        IServiceProvider services,
        IConfiguration configuration,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var proveedor = scope.ServiceProvider;

        var dbContext = proveedor.GetRequiredService<ApplicationDbContext>();

        if (dbContext.Database.IsRelational()
            && dbContext.Database.ProviderName?.Contains("SqlServer", StringComparison.OrdinalIgnoreCase) == true)
        {
            logger.LogInformation("Aplicando migraciones de base de datos...");
            await dbContext.Database.MigrateAsync(cancellationToken);
        }
        else
        {
            // Proveedor distinto de SQL Server (pruebas): el esquema se crea desde
            // cero con el modelo vigente, sin migraciones.
            await dbContext.Database.EnsureCreatedAsync(cancellationToken);
        }

        await SembrarPermisosAsync(dbContext, cancellationToken);
        await SembrarConfiguracionAsync(dbContext, configuration, cancellationToken);
        await SembrarRolesAsync(proveedor, dbContext, cancellationToken);
        await SembrarCatalogosAsync(dbContext, cancellationToken);
        await SembrarConstanciasBajaAsync(proveedor, dbContext, cancellationToken);
        await SembrarAdministradorAsync(proveedor, configuration, logger, cancellationToken);
    }

    private static async Task SembrarPermisosAsync(
        ApplicationDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var existentes = await dbContext.Permisos
            .ToDictionaryAsync(p => p.Clave, StringComparer.OrdinalIgnoreCase, cancellationToken);

        foreach (var definicion in PermisosSistema.Catalogo)
        {
            if (existentes.TryGetValue(definicion.Clave, out var permiso))
            {
                permiso.Modulo = definicion.Modulo;
                permiso.Accion = definicion.Accion;
                permiso.Descripcion = definicion.Descripcion;
                continue;
            }

            dbContext.Permisos.Add(new Permiso
            {
                Clave = definicion.Clave,
                Modulo = definicion.Modulo,
                Accion = definicion.Accion,
                Descripcion = definicion.Descripcion
            });
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Dos instancias arrancaron al mismo tiempo y otra insertó los
            // mismos permisos: se descartan los cambios locales y solo se
            // actualizan las descripciones de los registros ya existentes.
            dbContext.ChangeTracker.Clear();

            var actuales = await dbContext.Permisos
                .ToDictionaryAsync(p => p.Clave, StringComparer.OrdinalIgnoreCase, cancellationToken);

            foreach (var definicion in PermisosSistema.Catalogo)
            {
                if (actuales.TryGetValue(definicion.Clave, out var existente))
                {
                    existente.Modulo = definicion.Modulo;
                    existente.Accion = definicion.Accion;
                    existente.Descripcion = definicion.Descripcion;
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private static async Task SembrarConfiguracionAsync(
        ApplicationDbContext dbContext,
        IConfiguration configuration,
        CancellationToken cancellationToken)
    {
        var existe = await dbContext.ConfiguracionesGenerales
            .AnyAsync(c => c.Id == ConfiguracionGeneral.IdUnico, cancellationToken);

        if (existe)
        {
            return;
        }

        dbContext.ConfiguracionesGenerales.Add(new ConfiguracionGeneral
        {
            Id = ConfiguracionGeneral.IdUnico,
            NombreEmpresa = "Hospital Bendaña",
            ImagenesPath = configuration["Seed:ImagenesPath"] ?? @"C:\AssetManager\Fotos",
            FechaModificacion = DateTime.UtcNow,
            ModificadoPor = "Sistema"
        });

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Sembra los catálogos de estados, marcas, líneas, proveedores y departamentos si están vacíos.</summary>
    private static async Task SembrarCatalogosAsync(
        ApplicationDbContext dbContext,
        CancellationToken cancellationToken)
    {
        if (!await dbContext.Estados.AnyAsync(cancellationToken))
        {
            dbContext.Estados.AddRange(
                new Estado { Nombre = "Nuevo" },
                new Estado { Nombre = "Usado" },
                new Estado { Nombre = "Baja" });

            await dbContext.SaveChangesAsync(cancellationToken);
        }

        if (!await dbContext.Marcas.AnyAsync(cancellationToken))
        {
            dbContext.Marcas.AddRange(
                new Marca { Nombre = "Philips" },
                new Marca { Nombre = "GE Healthcare" },
                new Marca { Nombre = "Samsung" },
                new Marca { Nombre = "Mindray" },
                new Marca { Nombre = "Welch Allyn" },
                new Marca { Nombre = "Otro" });

            await dbContext.SaveChangesAsync(cancellationToken);
        }

        if (!await dbContext.Lineas.AnyAsync(cancellationToken))
        {
            dbContext.Lineas.AddRange(
                new Linea { Nombre = "Mobiliario y equipo de oficina" },
                new Linea { Nombre = "Mobiliario y equipo de hospital" },
                new Linea { Nombre = "Mobiliario y equipo de consultorio" },
                new Linea { Nombre = "Mobiliario y equipo médico" },
                new Linea { Nombre = "Equipo de seguridad" },
                new Linea { Nombre = "Papelería y útiles" },
                new Linea { Nombre = "Otros materiales de mantenimiento" },
                new Linea { Nombre = "Arrendamientos" });

            await dbContext.SaveChangesAsync(cancellationToken);
        }

        if (!await dbContext.Proveedores.AnyAsync(cancellationToken))
        {
            dbContext.Proveedores.AddRange(
                new Proveedor { Nombre = "Distribuidora Médica Central" },
                new Proveedor { Nombre = "Equipos Hospitalarios del Valle" },
                new Proveedor { Nombre = "Suministros Clínicos HN" },
                new Proveedor { Nombre = "Tecnología Biomédica SA" },
                new Proveedor { Nombre = "Muebles y Oficinas HN" });

            await dbContext.SaveChangesAsync(cancellationToken);
        }

        // Cuentas de departamento de prueba (formato 101-01); se reemplazan
        // cuando entre la base de datos real.
        var cuentasDePrueba = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Administración"] = "101-01",
            ["Enfermería"] = "101-02",
            ["Laboratorio Clínico"] = "101-03",
            ["Farmacia"] = "101-04",
            ["Mantenimiento"] = "101-05",
            ["Consulta Externa"] = "101-06"
        };

        if (!await dbContext.Departamentos.AnyAsync(cancellationToken))
        {
            dbContext.Departamentos.AddRange(
                cuentasDePrueba.Select(c => new Departamento
                {
                    Nombre = c.Key,
                    CuentaDepartamento = c.Value
                }));

            await dbContext.SaveChangesAsync(cancellationToken);
        }

        // En una BD ya sembrada los departamentos no tienen cuenta: se les
        // asigna la de prueba que les corresponde.
        var sinCuenta = await dbContext.Departamentos
            .Where(d => d.CuentaDepartamento == null)
            .ToListAsync(cancellationToken);

        var completados = false;

        foreach (var departamento in sinCuenta)
        {
            if (cuentasDePrueba.TryGetValue(departamento.Nombre, out var cuenta))
            {
                departamento.CuentaDepartamento = cuenta;
                completados = true;
            }
        }

        if (completados)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    /// <summary>
    /// Crea la constancia en Notificaciones de los activos dados de baja que
    /// aún no tienen una (los dados de baja antes de existir esta
    /// funcionalidad) y completa los destinatarios de las constancias que no
    /// los registran. Idempotente: el servicio no duplica por código.
    /// </summary>
    private static async Task SembrarConstanciasBajaAsync(
        IServiceProvider proveedor,
        ApplicationDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var notificaciones = proveedor.GetRequiredService<INotificacionService>();

        var bajas = await dbContext.Activos
            .AsNoTracking()
            .Where(a => a.Estado == "Baja")
            .ToListAsync(cancellationToken);

        foreach (var activo in bajas)
        {
            await notificaciones.RegistrarConstanciaBajaAsync(activo, cancellationToken);
        }

        // Constancias creadas antes de registrar destinatarios: se completan
        // con las listas configuradas (jefes de área y encargado AF).
        var configuracion = await dbContext.ConfiguracionesGenerales
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == ConfiguracionGeneral.IdUnico, cancellationToken);

        var destinatarios = string.Join(
            "; ",
            ListaCorreos.Separar(configuracion?.EmailsNotificacionBajas)
                .Concat(ListaCorreos.Separar(configuracion?.EmailsEncargadoAf))
                .Distinct(StringComparer.OrdinalIgnoreCase));

        var sinDestinatarios = await dbContext.Notificaciones
            .Where(n => n.Tipo == TiposNotificacion.Baja
                && (n.Destinatarios == null || n.Destinatarios == ""))
            .ToListAsync(cancellationToken);

        foreach (var constancia in sinDestinatarios)
        {
            constancia.Destinatarios = destinatarios;
        }

        if (sinDestinatarios.Count > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private static async Task SembrarRolesAsync(
        IServiceProvider proveedor,
        ApplicationDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var roleManager = proveedor.GetRequiredService<RoleManager<Rol>>();

        var roles = new[]
        {
            (Nombre: RolesSistema.Administrador, Descripcion: "Acceso completo al sistema"),
            (Nombre: RolesSistema.Consulta, Descripcion: "Acceso de solo lectura a todos los módulos"),
            (Nombre: RolesSistema.JefeDepartamento, Descripcion: "Acceso de solo lectura a todos los módulos"),
            (Nombre: RolesSistema.EncargadoAf, Descripcion: "Acceso de solo lectura a todos los módulos")
        };

        foreach (var (nombre, descripcion) in roles)
        {
            var rol = await roleManager.FindByNameAsync(nombre);

            if (rol is null)
            {
                rol = new Rol(nombre) { Descripcion = descripcion };
                var resultado = await roleManager.CreateAsync(rol);

                if (!resultado.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"No se pudo crear el rol '{nombre}': {string.Join("; ", resultado.Errors.Select(e => e.Description))}");
                }
            }
        }

        var permisos = await dbContext.Permisos
            .AsNoTracking()
            .Select(p => new { p.Id, p.Accion })
            .ToListAsync(cancellationToken);

        var administrador = await roleManager.FindByNameAsync(RolesSistema.Administrador)
            ?? throw new InvalidOperationException("El rol Administrador no existe.");

        await AsignarPermisosAsync(
            dbContext,
            administrador.Id,
            permisos.Select(p => p.Id).ToList(),
            cancellationToken);

        var rolesSoloLectura = new[]
        {
            RolesSistema.Consulta,
            RolesSistema.JefeDepartamento,
            RolesSistema.EncargadoAf
        };

        foreach (var nombreRol in rolesSoloLectura)
        {
            var rolSoloLectura = await roleManager.FindByNameAsync(nombreRol)
                ?? throw new InvalidOperationException($"El rol '{nombreRol}' no existe.");

            var deseados = permisos
                .Where(p => p.Accion == AccionesPermiso.Ver)
                .Select(p => p.Id)
                .ToList();

            // Jefes de área y encargado AF participan en la autorización en cascada.
            if (nombreRol == RolesSistema.JefeDepartamento || nombreRol == RolesSistema.EncargadoAf)
            {
                deseados.AddRange(
                    permisos
                        .Where(p => p.Accion == AccionesPermiso.Autorizar)
                        .Select(p => p.Id));
            }

            await AsignarPermisosAsync(
                dbContext,
                rolSoloLectura.Id,
                deseados,
                cancellationToken);
        }
    }

    private static async Task AsignarPermisosAsync(
        ApplicationDbContext dbContext,
        string rolId,
        IReadOnlyCollection<int> permisosDeseados,
        CancellationToken cancellationToken)
    {
        var actuales = await dbContext.RolesPermisos
            .Where(rp => rp.RolId == rolId)
            .Select(rp => rp.PermisoId)
            .ToListAsync(cancellationToken);

        var faltantes = permisosDeseados.Except(actuales).ToList();

        if (faltantes.Count == 0)
        {
            return;
        }

        try
        {
            dbContext.RolesPermisos.AddRange(faltantes.Select(permisoId => new RolPermiso
            {
                RolId = rolId,
                PermisoId = permisoId
            }));

            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Otra instancia asignó los mismos permisos en paralelo: no hay
            // nada pendiente que guardar.
            dbContext.ChangeTracker.Clear();
        }
    }

    private static async Task SembrarAdministradorAsync(
        IServiceProvider proveedor,
        IConfiguration configuration,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var userManager = proveedor.GetRequiredService<UserManager<ApplicationUser>>();

        var email = configuration["Seed:AdminEmail"];

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new InvalidOperationException(
                "Falta la clave 'Seed:AdminEmail' en la configuración (appsettings.json): " +
                "es obligatoria para crear el administrador inicial.");
        }

        var password = configuration["Seed:AdminPassword"] ?? PasswordAdministradorPredeterminada;

        var usuario = await userManager.FindByEmailAsync(email);

        if (usuario is null)
        {
            usuario = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                NombreCompleto = "Administrador del sistema",
                Activo = true,
                FechaCreacion = DateTime.UtcNow,
                DebeCambiarPassword = true,
                LockoutEnabled = true
            };

            var resultado = await userManager.CreateAsync(usuario, password);

            if (!resultado.Succeeded)
            {
                throw new InvalidOperationException(
                    $"No se pudo crear el usuario administrador: {string.Join("; ", resultado.Errors.Select(e => e.Description))}");
            }

            logger.LogWarning(
                "Usuario administrador inicial creado: {Email}. Se le exigirá cambiar la contraseña en el primer acceso.",
                email);
        }

        if (!await userManager.IsInRoleAsync(usuario, RolesSistema.Administrador))
        {
            var resultadoRol = await userManager.AddToRoleAsync(usuario, RolesSistema.Administrador);

            if (!resultadoRol.Succeeded)
            {
                throw new InvalidOperationException(
                    $"No se pudo asignar el rol Administrador: {string.Join("; ", resultadoRol.Errors.Select(e => e.Description))}");
            }
        }
    }
}
