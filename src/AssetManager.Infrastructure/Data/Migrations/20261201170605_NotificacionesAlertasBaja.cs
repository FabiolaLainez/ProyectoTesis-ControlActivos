using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetManager.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class NotificacionesAlertasBaja : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AniosVidaUtil",
                table: "ConfiguracionGeneral",
                type: "int",
                nullable: false,
                defaultValue: 5);

            migrationBuilder.AddColumn<string>(
                name: "EmailsNotificacionBajas",
                table: "ConfiguracionGeneral",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Notificaciones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Tipo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CodigoActivo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    DescripcionActivo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CentroCostosDepartamento = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Responsable = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    EstadoActivo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FechaFinVidaUtil = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Asunto = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    CuerpoHtml = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Destinatarios = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    EstadoEnvio = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ErrorEnvio = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FechaEnvio = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Intentos = table.Column<int>(type: "int", nullable: false),
                    FechaGeneracion = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notificaciones", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Notificaciones_EstadoEnvio",
                table: "Notificaciones",
                column: "EstadoEnvio");

            migrationBuilder.CreateIndex(
                name: "IX_Notificaciones_FechaGeneracion",
                table: "Notificaciones",
                column: "FechaGeneracion");

            migrationBuilder.CreateIndex(
                name: "IX_Notificaciones_Tipo_CodigoActivo",
                table: "Notificaciones",
                columns: new[] { "Tipo", "CodigoActivo" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Notificaciones");

            migrationBuilder.DropColumn(
                name: "AniosVidaUtil",
                table: "ConfiguracionGeneral");

            migrationBuilder.DropColumn(
                name: "EmailsNotificacionBajas",
                table: "ConfiguracionGeneral");
        }
    }
}
