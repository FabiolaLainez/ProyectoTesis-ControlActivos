using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetManager.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class InactividadYReactivacionCuentas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CodigoReactivacionExpira",
                table: "AspNetUsers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CodigoReactivacionHash",
                table: "AspNetUsers",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CodigoReactivacionIntentos",
                table: "AspNetUsers",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "DesactivadoPorInactividad",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CodigoReactivacionExpira",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "CodigoReactivacionHash",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "CodigoReactivacionIntentos",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "DesactivadoPorInactividad",
                table: "AspNetUsers");
        }
    }
}
