using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetManager.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class EstadosNuevoUsadoBaja : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Modelo nuevo de estados: solo Nuevo, Usado y Baja. Los activos
            // que usaban los estados anteriores se migran y sus filas del
            // catálogo se eliminan.
            migrationBuilder.Sql(
                "UPDATE Activos SET Estado = 'Usado' WHERE Estado IN ('Operativo', 'En mantenimiento');");
            migrationBuilder.Sql(
                "UPDATE Activos SET Estado = 'Baja' WHERE Estado = 'Fuera de servicio';");
            migrationBuilder.Sql(
                "DELETE FROM Estados WHERE Nombre IN ('Operativo', 'En mantenimiento', 'Fuera de servicio');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Reversión aproximada (pérdida de detalle): se restauran los tres
            // nombres de estado y los activos «Usado» vuelven a «Operativo»;
            // no es posible distinguir cuáles estaban «En mantenimiento» y
            // los que están en «Baja» permanecen en «Baja».
            migrationBuilder.Sql(
                "INSERT INTO Estados (Nombre) VALUES ('Operativo'), ('En mantenimiento'), ('Fuera de servicio');");
            migrationBuilder.Sql(
                "UPDATE Activos SET Estado = 'Operativo' WHERE Estado = 'Usado';");
        }
    }
}
