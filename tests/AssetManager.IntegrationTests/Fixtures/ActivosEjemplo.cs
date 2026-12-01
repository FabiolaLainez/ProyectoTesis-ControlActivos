using AssetManager.Domain.Entities;

namespace AssetManager.IntegrationTests.Fixtures;

/// <summary>
/// Activos que utilizan las pruebas de integración. La aplicación ya no siembra
/// datos de ejemplo, así que cada base temporal de prueba los inserta por su
/// cuenta antes de ejecutar los casos.
/// </summary>
public static class ActivosEjemplo
{
    public static IReadOnlyList<Activo> Crear() =>
    [
        new()
        {
            Codigo = "371",
            CodigoInventario = "00371",
            DescripcionEquipo = "Monitor de signos vitales",
            Unidad = "Unidad",
            CentroCostosDepartamento = "Enfermería",
            Ubicacion = "Piso 2, Sala 204",
            Modelo = "IntelliVue MX40",
            Serie = "PH-2024-001",
            Marca = "Philips",
            Estado = "Operativo",
            Linea = "Mobiliario y equipo médico",
            Tipo = "Propio",
            Responsable = "María López",
            NumeroFactura = "FAC-2024-001",
            FechaFactura = new DateTime(2024, 3, 15),
            NombreProveedor = "Distribuidora Médica Central"
        },
        new()
        {
            Codigo = "372",
            CodigoInventario = "00372",
            DescripcionEquipo = "Cama hospitalaria eléctrica",
            Unidad = "Unidad",
            CentroCostosDepartamento = "Enfermería",
            Ubicacion = "Piso 3, Sala 310",
            Modelo = "Advance 2000",
            Serie = "GH-2023-118",
            Marca = "GE Healthcare",
            Estado = "Operativo",
            Linea = "Mobiliario y equipo de hospital",
            Tipo = "Propio",
            Responsable = "Carlos Mejía",
            NumeroFactura = "FAC-2023-118",
            FechaFactura = new DateTime(2023, 11, 8),
            NombreProveedor = "Equipos Hospitalarios del Valle"
        },
        new()
        {
            Codigo = "374",
            CodigoInventario = "00374",
            DescripcionEquipo = "Refrigerador para vacunas",
            Unidad = "Unidad",
            CentroCostosDepartamento = "Farmacia",
            Ubicacion = "Piso 1, Farmacia",
            Modelo = "TC-120",
            Serie = "SM-2024-077",
            Marca = "Samsung",
            Estado = "Operativo",
            Linea = "Mobiliario y equipo médico",
            Tipo = "Propio",
            Responsable = "Luis Hernández",
            NumeroFactura = "FAC-2024-077",
            FechaFactura = new DateTime(2024, 8, 2),
            NombreProveedor = "Tecnología Biomédica SA"
        },
        new()
        {
            Codigo = "375",
            CodigoInventario = "00375",
            DescripcionEquipo = "Lámpara de examen clínico",
            Unidad = "Unidad",
            CentroCostosDepartamento = "Consulta Externa",
            Ubicacion = "Piso 1, Consultorio 3",
            Modelo = "LX-300",
            Serie = "WA-2023-032",
            Marca = "Welch Allyn",
            Estado = "Operativo",
            Linea = "Mobiliario y equipo de consultorio",
            Tipo = "Propio",
            Responsable = "Ana Torres",
            NumeroFactura = "FAC-2023-032",
            FechaFactura = new DateTime(2023, 4, 12),
            NombreProveedor = "Distribuidora Médica Central"
        }
    ];
}
