using AssetManager.Domain.Security;
using AssetManager.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace AssetManager.IntegrationTests;

public sealed class RolesIntegrationTests : IntegrationTestBase
{
    [Theory]
    [InlineData(RolesSistema.JefeDepartamento)]
    [InlineData(RolesSistema.EncargadoAf)]
    public async Task Seed_da_lectura_mas_autorizacion_de_baja_a_los_roles_de_aprobacion(string nombreRol)
    {
        var acciones = await ConsultarDbAsync(async dbContext =>
        {
            var rol = await dbContext.Roles
                .AsNoTracking()
                .SingleOrDefaultAsync(rolDb => rolDb.Name == nombreRol)
                ?? throw new InvalidOperationException($"El rol '{nombreRol}' no existe.");

            return await dbContext.RolesPermisos
                .AsNoTracking()
                .Where(rolPermiso => rolPermiso.RolId == rol.Id)
                .Join(
                    dbContext.Permisos.AsNoTracking(),
                    rolPermiso => rolPermiso.PermisoId,
                    permiso => permiso.Id,
                    (_, permiso) => permiso.Accion)
                .ToListAsync();
        });

        Assert.NotEmpty(acciones);

        // Lectura general más la autorización en cascada de bajas.
        Assert.All(
            acciones,
            accion => Assert.True(
                accion == AccionesPermiso.Ver || accion == AccionesPermiso.Autorizar,
                $"Acción inesperada para '{nombreRol}': {accion}"));

        Assert.Contains(AccionesPermiso.Autorizar, acciones);
    }

    [Fact]
    public async Task Los_roles_de_lectura_solo_tienen_ver_y_autorizar_bajas()
    {
        var permisosEscritura = await ConsultarDbAsync(async dbContext =>
        {
            var claves = await dbContext.Roles
                .AsNoTracking()
                .Where(rol => rol.Name == RolesSistema.JefeDepartamento
                    || rol.Name == RolesSistema.EncargadoAf)
                .SelectMany(rol => dbContext.RolesPermisos
                    .Where(rolPermiso => rolPermiso.RolId == rol.Id)
                    .Join(
                        dbContext.Permisos.AsNoTracking(),
                        rolPermiso => rolPermiso.PermisoId,
                        permiso => permiso.Id,
                        (_, permiso) => permiso.Clave))
                .ToListAsync();

            return claves
                .Where(clave => !clave.EndsWith(".Ver", StringComparison.Ordinal)
                    && clave != PermisosSistema.NotificacionesAutorizar)
                .ToList();
        });

        Assert.Empty(permisosEscritura);
    }
}
