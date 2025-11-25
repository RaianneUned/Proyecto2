using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Proyecto2.Migrations
{
    /// <inheritdoc />
    public partial class ManageCursosAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ActualizadoEnUtc",
                table: "Cursos",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ActualizadoPorId",
                table: "Cursos",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Cursos_ActualizadoPorId",
                table: "Cursos",
                column: "ActualizadoPorId");

            migrationBuilder.AddForeignKey(
                name: "FK_Cursos_Docentes_ActualizadoPorId",
                table: "Cursos",
                column: "ActualizadoPorId",
                principalTable: "Docentes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Cursos_Docentes_ActualizadoPorId",
                table: "Cursos");

            migrationBuilder.DropIndex(
                name: "IX_Cursos_ActualizadoPorId",
                table: "Cursos");

            migrationBuilder.DropColumn(
                name: "ActualizadoEnUtc",
                table: "Cursos");

            migrationBuilder.DropColumn(
                name: "ActualizadoPorId",
                table: "Cursos");
        }
    }
}
