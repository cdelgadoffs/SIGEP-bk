using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sigep.Data.Migraciones
{
    /// <inheritdoc />
    public partial class VersionYDatosDeSesion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Version",
                table: "Sesiones");

            migrationBuilder.AddColumn<int>(
                name: "Version",
                table: "Sesiones",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "ActaBloques",
                table: "Sesiones",
                type: "json",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Asistentes",
                table: "Sesiones",
                type: "json",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ActaBloques",
                table: "Sesiones");

            migrationBuilder.DropColumn(
                name: "Asistentes",
                table: "Sesiones");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "Sesiones");

            migrationBuilder.AddColumn<byte[]>(
                name: "Version",
                table: "Sesiones",
                type: "rowversion",
                rowVersion: true,
                nullable: false);
        }
    }
}
