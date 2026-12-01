namespace AssetManager.Web.Services;

/// <summary>
/// Listas estáticas que todavía alimentan algunos selectores del formulario de activos
/// (tipos y responsables).
/// Los estados, marcas, líneas, proveedores y departamentos se leen desde la base de
/// datos vía <c>IActivoService.ObtenerCatalogosAsync</c>; los activos en sí viven en la
/// tabla <c>Activos</c>.
/// </summary>
public static class DatosEjemploActivos
{
    public static IReadOnlyList<string> Tipos { get; } =
    [
        "Propio",
        "Alquiler",
        "Comodato",
        "Ajenos",
        "Arrendamiento",
        "Arrendamiento-propio"
    ];

    public static IReadOnlyList<string> Responsables { get; } =
    [
        "María López",
        "Carlos Mejía",
        "Ana Torres",
        "Luis Hernández",
        "Jorge Ramírez",
        "Sofía Castro"
    ];
}
