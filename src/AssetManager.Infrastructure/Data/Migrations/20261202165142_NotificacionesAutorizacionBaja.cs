using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssetManager.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class NotificacionesAutorizacionBaja : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "EncargadoApruebaFecha",
                table: "Notificaciones",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EncargadoApruebaPor",
                table: "Notificaciones",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EstadoAutorizacion",
                table: "Notificaciones",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Pendiente");

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaFactura",
                table: "Notificaciones",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaSolicitud",
                table: "Notificaciones",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "JefeApruebaFecha",
                table: "Notificaciones",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "JefeApruebaPor",
                table: "Notificaciones",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RechazoFecha",
                table: "Notificaciones",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RechazoMotivo",
                table: "Notificaciones",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RechazoPor",
                table: "Notificaciones",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmailsEncargadoAf",
                table: "ConfiguracionGeneral",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notificaciones_EstadoAutorizacion",
                table: "Notificaciones",
                column: "EstadoAutorizacion");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Notificaciones_EstadoAutorizacion",
                table: "Notificaciones");

            migrationBuilder.DropColumn(
                name: "EncargadoApruebaFecha",
                table: "Notificaciones");

            migrationBuilder.DropColumn(
                name: "EncargadoApruebaPor",
                table: "Notificaciones");

            migrationBuilder.DropColumn(
                name: "EstadoAutorizacion",
                table: "Notificaciones");

            migrationBuilder.DropColumn(
                name: "FechaFactura",
                table: "Notificaciones");

            migrationBuilder.DropColumn(
                name: "FechaSolicitud",
                table: "Notificaciones");

            migrationBuilder.DropColumn(
                name: "JefeApruebaFecha",
                table: "Notificaciones");

            migrationBuilder.DropColumn(
                name: "JefeApruebaPor",
                table: "Notificaciones");

            migrationBuilder.DropColumn(
                name: "RechazoFecha",
                table: "Notificaciones");

            migrationBuilder.DropColumn(
                name: "RechazoMotivo",
                table: "Notificaciones");

            migrationBuilder.DropColumn(
                name: "RechazoPor",
                table: "Notificaciones");

            migrationBuilder.DropColumn(
                name: "EmailsEncargadoAf",
                table: "ConfiguracionGeneral");
        }
    }
}
