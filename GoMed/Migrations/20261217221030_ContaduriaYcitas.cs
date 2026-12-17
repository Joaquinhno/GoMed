using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GoMed.Migrations
{
    /// <inheritdoc />
    public partial class ContaduriaYcitas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "ValorConsultaDefecto",
                table: "Medicos",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaPago",
                table: "Citas",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MetodoPago",
                table: "Citas",
                type: "TEXT",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Pagada",
                table: "Citas",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "Valor",
                table: "Citas",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ValorConsultaDefecto",
                table: "Medicos");

            migrationBuilder.DropColumn(
                name: "FechaPago",
                table: "Citas");

            migrationBuilder.DropColumn(
                name: "MetodoPago",
                table: "Citas");

            migrationBuilder.DropColumn(
                name: "Pagada",
                table: "Citas");

            migrationBuilder.DropColumn(
                name: "Valor",
                table: "Citas");
        }
    }
}
