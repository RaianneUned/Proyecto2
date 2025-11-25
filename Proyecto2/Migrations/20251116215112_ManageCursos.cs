using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Proyecto2.Migrations
{
    /// <inheritdoc />
    public partial class ManageCursos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CreadoEnUtc",
                table: "Cursos",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<Guid>(
                name: "CreadoPorId",
                table: "Cursos",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Creditos",
                table: "Cursos",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Descripcion",
                table: "Cursos",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Cursos_Codigo",
                table: "Cursos",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Cursos_CreadoPorId",
                table: "Cursos",
                column: "CreadoPorId");

            migrationBuilder.AddForeignKey(
                name: "FK_Cursos_Docentes_CreadoPorId",
                table: "Cursos",
                column: "CreadoPorId",
                principalTable: "Docentes",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Cursos_Docentes_CreadoPorId",
                table: "Cursos");

            migrationBuilder.DropIndex(
                name: "IX_Cursos_Codigo",
                table: "Cursos");

            migrationBuilder.DropIndex(
                name: "IX_Cursos_CreadoPorId",
                table: "Cursos");

            migrationBuilder.DropColumn(
                name: "CreadoEnUtc",
                table: "Cursos");

            migrationBuilder.DropColumn(
                name: "CreadoPorId",
                table: "Cursos");

            migrationBuilder.DropColumn(
                name: "Creditos",
                table: "Cursos");

            migrationBuilder.DropColumn(
                name: "Descripcion",
                table: "Cursos");
        }
    }
}
