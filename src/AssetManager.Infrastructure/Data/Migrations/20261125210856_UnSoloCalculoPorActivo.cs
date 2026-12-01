using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetManager.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class UnSoloCalculoPorActivo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Un solo cálculo por activo: antes de crear el índice único se
            // eliminan los cálculos más antiguos de cada activo y se conserva
            // el más reciente. Es un borrado por SQL directo, por lo que no
            // pasa por el interceptor de auditoría.
            migrationBuilder.Sql(
                """
                WITH duplicados AS (
                    SELECT Id,
                           ROW_NUMBER() OVER (
                               PARTITION BY CodigoActivo
                               ORDER BY FechaRegistro DESC, Id DESC) AS Fila
                    FROM Depreciaciones)
                DELETE FROM duplicados WHERE Fila > 1;
                """);

            migrationBuilder.DropIndex(
                name: "IX_Depreciaciones_CodigoActivo_FechaRegistro",
                table: "Depreciaciones");

            migrationBuilder.CreateIndex(
                name: "IX_Depreciaciones_CodigoActivo",
                table: "Depreciaciones",
                column: "CodigoActivo",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Depreciaciones_CodigoActivo",
                table: "Depreciaciones");

            migrationBuilder.CreateIndex(
                name: "IX_Depreciaciones_CodigoActivo_FechaRegistro",
                table: "Depreciaciones",
                columns: new[] { "CodigoActivo", "FechaRegistro" });
        }
    }
}

