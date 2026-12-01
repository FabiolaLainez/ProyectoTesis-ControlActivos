using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetManager.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class QuitarMedidaActivo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Medida",
                table: "Activos");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Medida",
                table: "Activos",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);
        }
    }
}
