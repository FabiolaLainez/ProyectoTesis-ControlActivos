using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetManager.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class RenombrarCuentaDepartamento : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "CuentaContable",
                table: "Departamentos",
                newName: "CuentaDepartamento");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "CuentaDepartamento",
                table: "Departamentos",
                newName: "CuentaContable");
        }
    }
}
