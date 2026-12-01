using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetManager.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class PersistirDepreciaciones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Depreciaciones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CodigoActivo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    DescripcionActivo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    FechaAdquisicion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ValorAdquisicion = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ValorMercado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    FechaInicioDepreciacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaFinalDepreciacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TasaDepreciacion = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    AniosVidaUtil = table.Column<int>(type: "int", nullable: false),
                    ValorDepreciacionMensual = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    NumeroCompra = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    NombreProveedor = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    TipoDepreciacion = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MetodoDepreciacion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    FechaRegistro = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RegistradoPor = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Depreciaciones", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Depreciaciones_CodigoActivo_FechaRegistro",
                table: "Depreciaciones",
                columns: new[] { "CodigoActivo", "FechaRegistro" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Depreciaciones");
        }
    }
}
