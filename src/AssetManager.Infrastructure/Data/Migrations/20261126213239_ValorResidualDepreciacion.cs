using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetManager.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class ValorResidualDepreciacion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "ValorDepreciacionAnual",
                table: "Depreciaciones",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ValorResidual",
                table: "Depreciaciones",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            // Recalcula los cálculos existentes con la fórmula vigente:
            // anual = (costo − residual) ÷ años y mensual = anual ÷ 12.
            migrationBuilder.Sql(
                """
                UPDATE Depreciaciones
                SET ValorDepreciacionAnual = ROUND(
                        (ValorAdquisicion - ValorResidual) / NULLIF(AniosVidaUtil, 0), 2),
                    ValorDepreciacionMensual = ROUND(
                        ROUND((ValorAdquisicion - ValorResidual) / NULLIF(AniosVidaUtil, 0), 2) / 12, 2);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ValorDepreciacionAnual",
                table: "Depreciaciones");

            migrationBuilder.DropColumn(
                name: "ValorResidual",
                table: "Depreciaciones");
        }
    }
}

