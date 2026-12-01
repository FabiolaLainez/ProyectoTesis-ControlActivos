using System.Text.Encodings.Web;
using System.Text.Json;
using AssetManager.Application.Interfaces;
using AssetManager.Domain.Common;
using AssetManager.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AssetManager.Infrastructure.Data.Interceptors;

/// <summary>
/// Genera registros de auditoría para las entidades que implementan <see cref="IAuditable"/>.
/// Guarda el estado anterior y posterior en JSON, sin navegaciones ni datos sensibles.
/// </summary>
public sealed class AuditoriaInterceptor : SaveChangesInterceptor
{
    private static readonly JsonSerializerOptions OpcionesJson = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static readonly HashSet<string> PropiedadesSensibles = new(StringComparer.OrdinalIgnoreCase)
    {
        nameof(ApplicationUser.PasswordHash),
        nameof(ApplicationUser.SecurityStamp),
        nameof(ApplicationUser.ConcurrencyStamp),
        nameof(ApplicationUser.AccessFailedCount),
        nameof(ApplicationUser.LockoutEnd),
        nameof(ApplicationUser.CodigoReactivacionHash)
    };

    private readonly ICurrentUserService _currentUser;

    /// <summary>
    /// Registros de auditoría de entidades cuya clave la genera la base de datos. EF usa
    /// un valor temporal hasta ejecutar el INSERT, por lo que se insertan recién en
    /// <see cref="SavedChanges"/> cuando existe el identificador real.
    /// </summary>
    private readonly List<(AuditoriaLog Registro, EntityEntry Entrada)> _pendientesPorAsignar = [];

    public AuditoriaInterceptor(ICurrentUserService currentUser)
    {
        _currentUser = currentUser;
    }

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        if (eventData.Context is not null)
        {
            GenerarRegistros(eventData.Context);
        }

        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not null)
        {
            GenerarRegistros(eventData.Context);
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override int SavedChanges(
        SaveChangesCompletedEventData eventData,
        int result)
    {
        if (eventData.Context is not null)
        {
            RegistrarPendientes(eventData.Context);
        }

        return base.SavedChanges(eventData, result);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not null)
        {
            await RegistrarPendientesAsync(eventData.Context, cancellationToken);
        }

        return await base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData)
    {
        // Si el guardado falló, la entidad tampoco se creó: se descartan los pendientes.
        _pendientesPorAsignar.Clear();
        base.SaveChangesFailed(eventData);
    }

    public override Task SaveChangesFailedAsync(
        DbContextErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        _pendientesPorAsignar.Clear();
        return base.SaveChangesFailedAsync(eventData, cancellationToken);
    }

    private void GenerarRegistros(DbContext context)
    {
        context.ChangeTracker.DetectChanges();

        var fecha = DateTime.UtcNow;
        var usuarioId = _currentUser.UsuarioId;
        var usuarioNombre = _currentUser.Nombre ?? "Sistema";
        var ip = _currentUser.Ip ?? string.Empty;
        var registros = new List<AuditoriaLog>();
        var permisosAgregados = new Dictionary<string, List<int>>(StringComparer.Ordinal);
        var permisosQuitados = new Dictionary<string, List<int>>(StringComparer.Ordinal);

        foreach (var entrada in context.ChangeTracker.Entries<IAuditable>())
        {
            if (entrada.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
            {
                continue;
            }

            // Los cambios de la tabla puente se agrupan en un único registro por rol.
            if (entrada.Entity is RolPermiso rolPermiso)
            {
                if (entrada.State == EntityState.Added)
                {
                    AgregarPermiso(permisosAgregados, rolPermiso.RolId, rolPermiso.PermisoId);
                }
                else if (entrada.State == EntityState.Deleted)
                {
                    AgregarPermiso(permisosQuitados, rolPermiso.RolId, rolPermiso.PermisoId);
                }

                continue;
            }

            if (entrada.State == EntityState.Modified
                && !entrada.Properties.Any(p => p.IsModified && !PropiedadesSensibles.Contains(p.Metadata.Name)))
            {
                continue;
            }

            var accion = entrada.State switch
            {
                EntityState.Added => AccionesAuditoria.Crear,
                EntityState.Modified => AccionesAuditoria.Editar,
                EntityState.Deleted => AccionesAuditoria.Eliminar,
                _ => null
            };

            if (accion is null)
            {
                continue;
            }

            var valoresAntes = entrada.State == EntityState.Added ? null : entrada.OriginalValues;
            var valoresDespues = entrada.State == EntityState.Deleted ? null : entrada.CurrentValues;

            var datosAntes = valoresAntes is null ? null : Serializar(entrada, valoresAntes);
            var datosDespues = valoresDespues is null ? null : Serializar(entrada, valoresDespues);

            if (entrada.State == EntityState.Modified && string.Equals(datosAntes, datosDespues, StringComparison.Ordinal))
            {
                continue;
            }

            var registro = new AuditoriaLog
            {
                UsuarioId = usuarioId,
                UsuarioNombre = usuarioNombre,
                Accion = accion,
                Entidad = entrada.Metadata.ClrType.Name,
                EntidadId = ObtenerEntidadId(entrada, valoresDespues ?? valoresAntes),
                DatosAntes = datosAntes,
                DatosDespues = datosDespues,
                Fecha = fecha,
                Ip = ip
            };

            if (entrada.State == EntityState.Added && !entrada.IsKeySet)
            {
                // Clave generada por la base de datos (Identity): el valor real solo
                // existe después del INSERT.
                _pendientesPorAsignar.Add((registro, entrada));
            }
            else
            {
                registros.Add(registro);
            }
        }

        foreach (var rolId in permisosAgregados.Keys.Union(permisosQuitados.Keys, StringComparer.Ordinal))
        {
            var agregados = permisosAgregados.GetValueOrDefault(rolId, []);
            var quitados = permisosQuitados.GetValueOrDefault(rolId, []);

            if (agregados.Count == 0 && quitados.Count == 0)
            {
                continue;
            }

            var accion = agregados.Count > 0 && quitados.Count == 0
                ? AccionesAuditoria.Crear
                : quitados.Count > 0 && agregados.Count == 0
                    ? AccionesAuditoria.Eliminar
                    : AccionesAuditoria.Editar;

            registros.Add(new AuditoriaLog
            {
                UsuarioId = usuarioId,
                UsuarioNombre = usuarioNombre,
                Accion = accion,
                Entidad = nameof(RolPermiso),
                EntidadId = rolId,
                DatosAntes = quitados.Count == 0
                    ? null
                    : JsonSerializer.Serialize(new { PermisoIds = quitados.OrderBy(id => id).ToArray() }, OpcionesJson),
                DatosDespues = agregados.Count == 0
                    ? null
                    : JsonSerializer.Serialize(new { PermisoIds = agregados.OrderBy(id => id).ToArray() }, OpcionesJson),
                Fecha = fecha,
                Ip = ip,
                Notas = "Cambio de asignación de permisos del rol"
            });
        }

        if (registros.Count > 0)
        {
            context.Set<AuditoriaLog>().AddRange(registros);
        }
    }

    /// <summary>
    /// Inserta los registros que esperaban la clave generada por la base de datos, ya
    /// que solo después del INSERT es posible conocer el identificador real.
    /// </summary>
    private void RegistrarPendientes(DbContext context)
    {
        if (_pendientesPorAsignar.Count == 0)
        {
            return;
        }

        var pendientes = new List<(AuditoriaLog Registro, EntityEntry Entrada)>(_pendientesPorAsignar);
        _pendientesPorAsignar.Clear();

        foreach (var (registro, entrada) in pendientes)
        {
            if (entrada.IsKeySet)
            {
                registro.EntidadId = ObtenerEntidadId(entrada, entrada.CurrentValues);
            }

            context.Set<AuditoriaLog>().Add(registro);
        }

        context.SaveChanges();
    }

    private async Task RegistrarPendientesAsync(
        DbContext context,
        CancellationToken cancellationToken)
    {
        if (_pendientesPorAsignar.Count == 0)
        {
            return;
        }

        var pendientes = new List<(AuditoriaLog Registro, EntityEntry Entrada)>(_pendientesPorAsignar);
        _pendientesPorAsignar.Clear();

        foreach (var (registro, entrada) in pendientes)
        {
            if (entrada.IsKeySet)
            {
                registro.EntidadId = ObtenerEntidadId(entrada, entrada.CurrentValues);
            }

            context.Set<AuditoriaLog>().Add(registro);
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private static void AgregarPermiso(IDictionary<string, List<int>> coleccion, string rolId, int permisoId)
    {
        if (!coleccion.TryGetValue(rolId, out var permisos))
        {
            permisos = [];
            coleccion[rolId] = permisos;
        }

        permisos.Add(permisoId);
    }

    private static string? ObtenerEntidadId(EntityEntry entrada, PropertyValues? valores)
    {
        var clavePrimaria = entrada.Metadata.FindPrimaryKey();

        if (clavePrimaria is null || valores is null)
        {
            return null;
        }

        var partes = clavePrimaria.Properties
            .Select(propiedad => valores[propiedad]?.ToString())
            .Where(valor => !string.IsNullOrWhiteSpace(valor))
            .ToArray();

        return partes.Length == 0 ? null : string.Join(":", partes);
    }

    private static string Serializar(EntityEntry entrada, PropertyValues valores)
    {
        var datos = new Dictionary<string, object?>(StringComparer.Ordinal);

        foreach (var propiedad in entrada.Metadata.GetProperties())
        {
            if (propiedad.PropertyInfo is null || PropiedadesSensibles.Contains(propiedad.Name))
            {
                continue;
            }

            datos[propiedad.Name] = valores[propiedad];
        }

        return JsonSerializer.Serialize(datos, OpcionesJson);
    }
}
