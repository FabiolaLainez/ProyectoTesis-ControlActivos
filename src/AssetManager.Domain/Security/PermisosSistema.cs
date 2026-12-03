namespace AssetManager.Domain.Security;

public static class ModulosPermiso
{
    public const string Usuarios = "Usuarios";
    public const string Roles = "Roles";
    public const string Configuracion = "Configuracion";
    public const string Auditoria = "Auditoria";
    public const string Activos = "Activos";
    public const string Categorias = "Categorias";
    public const string Asignaciones = "Asignaciones";
    public const string Mantenimientos = "Mantenimientos";
    public const string Notificaciones = "Notificaciones";
    public const string Reportes = "Reportes";
    public const string Importacion = "Importacion";

    public static readonly IReadOnlyList<string> Todos =
    [
        Usuarios, Roles, Configuracion, Auditoria, Activos, Categorias,
        Asignaciones, Mantenimientos, Notificaciones, Reportes, Importacion
    ];
}

public static class AccionesPermiso
{
    public const string Ver = "Ver";
    public const string Crear = "Crear";
    public const string Editar = "Editar";
    public const string Eliminar = "Eliminar";
    public const string Autorizar = "Autorizar";
}

public sealed record PermisoDefinicion(string Clave, string Modulo, string Accion, string Descripcion);

public static class PermisosSistema
{
    public const string UsuariosVer = "Usuarios.Ver";
    public const string UsuariosCrear = "Usuarios.Crear";
    public const string UsuariosEditar = "Usuarios.Editar";
    public const string UsuariosEliminar = "Usuarios.Eliminar";

    public const string RolesVer = "Roles.Ver";
    public const string RolesCrear = "Roles.Crear";
    public const string RolesEditar = "Roles.Editar";
    public const string RolesEliminar = "Roles.Eliminar";

    public const string ConfiguracionVer = "Configuracion.Ver";
    public const string ConfiguracionEditar = "Configuracion.Editar";

    public const string AuditoriaVer = "Auditoria.Ver";

    public const string ActivosVer = "Activos.Ver";
    public const string ActivosCrear = "Activos.Crear";
    public const string ActivosEditar = "Activos.Editar";
    public const string CategoriasVer = "Categorias.Ver";
    public const string CategoriasCrear = "Categorias.Crear";
    public const string CategoriasEditar = "Categorias.Editar";
    public const string CategoriasEliminar = "Categorias.Eliminar";
    public const string AsignacionesVer = "Asignaciones.Ver";
    public const string MantenimientosVer = "Mantenimientos.Ver";
    public const string NotificacionesVer = "Notificaciones.Ver";
    public const string NotificacionesEditar = "Notificaciones.Editar";
    public const string NotificacionesAutorizar = "Notificaciones.Autorizar";
    public const string ReportesVer = "Reportes.Ver";
    public const string ImportacionVer = "Importacion.Ver";

    /// <summary>
    /// Catálogo base de permisos. Incluye los permisos de la Fase 1 y los de módulos futuros,
    /// de modo que la matriz de roles ya quede preparada para agregar nuevas acciones.
    /// </summary>
    public static IReadOnlyList<PermisoDefinicion> Catalogo { get; } = Construir();

    public static IReadOnlyList<PermisoDefinicion> PermisosDeLectura =>
        Catalogo.Where(p => p.Accion == AccionesPermiso.Ver).ToList();

    private static IReadOnlyList<PermisoDefinicion> Construir()
    {
        var catalogo = new List<PermisoDefinicion>();

        Agregar(catalogo, ModulosPermiso.Usuarios, [
            (AccionesPermiso.Ver, "Consultar usuarios"),
            (AccionesPermiso.Crear, "Crear usuarios"),
            (AccionesPermiso.Editar, "Editar usuarios, asignar roles y resetear contraseñas"),
            (AccionesPermiso.Eliminar, "Desactivar usuarios")
        ]);

        Agregar(catalogo, ModulosPermiso.Roles, [
            (AccionesPermiso.Ver, "Consultar roles"),
            (AccionesPermiso.Crear, "Crear roles"),
            (AccionesPermiso.Editar, "Editar roles y sus permisos"),
            (AccionesPermiso.Eliminar, "Eliminar roles")
        ]);

        Agregar(catalogo, ModulosPermiso.Configuracion, [
            (AccionesPermiso.Ver, "Consultar la configuración general"),
            (AccionesPermiso.Editar, "Editar la configuración general")
        ]);

        Agregar(catalogo, ModulosPermiso.Auditoria, [
            (AccionesPermiso.Ver, "Consultar la bitácora de auditoría")
        ]);

        Agregar(catalogo, ModulosPermiso.Activos, [
            (AccionesPermiso.Ver, "Consultar activos"),
            (AccionesPermiso.Crear, "Crear activos"),
            (AccionesPermiso.Editar, "Editar activos"),
            (AccionesPermiso.Eliminar, "Eliminar activos")
        ]);

        Agregar(catalogo, ModulosPermiso.Categorias, [
            (AccionesPermiso.Ver, "Consultar categorías"),
            (AccionesPermiso.Crear, "Crear categorías"),
            (AccionesPermiso.Editar, "Editar categorías"),
            (AccionesPermiso.Eliminar, "Eliminar categorías")
        ]);

        Agregar(catalogo, ModulosPermiso.Asignaciones, [
            (AccionesPermiso.Ver, "Consultar asignaciones"),
            (AccionesPermiso.Crear, "Crear asignaciones"),
            (AccionesPermiso.Editar, "Editar asignaciones"),
            (AccionesPermiso.Eliminar, "Eliminar asignaciones")
        ]);

        Agregar(catalogo, ModulosPermiso.Mantenimientos, [
            (AccionesPermiso.Ver, "Consultar mantenimientos"),
            (AccionesPermiso.Crear, "Crear mantenimientos"),
            (AccionesPermiso.Editar, "Editar mantenimientos"),
            (AccionesPermiso.Eliminar, "Eliminar mantenimientos")
        ]);

        Agregar(catalogo, ModulosPermiso.Notificaciones, [
            (AccionesPermiso.Ver, "Consultar notificaciones"),
            (AccionesPermiso.Editar, "Gestionar notificaciones"),
            (AccionesPermiso.Autorizar, "Aprobar o rechazar las bajas de activos")
        ]);

        Agregar(catalogo, ModulosPermiso.Reportes, [
            (AccionesPermiso.Ver, "Consultar reportes")
        ]);

        Agregar(catalogo, ModulosPermiso.Importacion, [
            (AccionesPermiso.Ver, "Consultar importaciones"),
            (AccionesPermiso.Crear, "Ejecutar importaciones")
        ]);

        return catalogo;
    }

    private static void Agregar(
        ICollection<PermisoDefinicion> catalogo,
        string modulo,
        IEnumerable<(string Accion, string Descripcion)> acciones)
    {
        foreach (var (accion, descripcion) in acciones)
        {
            catalogo.Add(new PermisoDefinicion($"{modulo}.{accion}", modulo, accion, descripcion));
        }
    }
}

public static class RolesSistema
{
    public const string Administrador = "Administrador";
    public const string Consulta = "Consulta";
    public const string JefeDepartamento = "Jefe de departamento";
    public const string EncargadoAf = "Encargado AF";
}
