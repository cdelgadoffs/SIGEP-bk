using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sigep.Data.Migraciones
{
    /// <inheritdoc />
    public partial class Calendario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CreadaPor",
                table: "Sesiones",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Calendarios",
                columns: table => new
                {
                    Anio = table.Column<int>(type: "int", nullable: false),
                    DiaSemana = table.Column<int>(type: "int", nullable: false),
                    Vacaciones = table.Column<string>(type: "json", nullable: false),
                    Asuetos = table.Column<string>(type: "json", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    ModificadoEn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ModificadoPor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Calendarios", x => x.Anio);
                    table.CheckConstraint("CK_Calendarios_DiaSemana", "[DiaSemana] BETWEEN 1 AND 5");
                });

            migrationBuilder.CreateTable(
                name: "Generaciones",
                columns: table => new
                {
                    Id = table.Column<string>(type: "varchar(60)", unicode: false, maxLength: 60, nullable: false),
                    Anio = table.Column<int>(type: "int", nullable: false),
                    CreadoEn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreadoPor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Calendario = table.Column<string>(type: "json", nullable: true),
                    Resumen = table.Column<string>(type: "json", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Generaciones", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ArchivoSesiones",
                columns: table => new
                {
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    GeneracionId = table.Column<string>(type: "varchar(60)", unicode: false, maxLength: 60, nullable: false),
                    Tipo = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Celebrada = table.Column<bool>(type: "bit", nullable: false),
                    CelebradaEn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    NumeroAncla = table.Column<int>(type: "int", nullable: true),
                    ListaCerrada = table.Column<bool>(type: "bit", nullable: false),
                    HoraInicio = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    HoraFin = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FijosTratados = table.Column<string>(type: "json", nullable: true),
                    Asistentes = table.Column<string>(type: "json", nullable: true),
                    ActaBloques = table.Column<string>(type: "json", nullable: true),
                    CreadaEn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreadaPor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Version = table.Column<int>(type: "int", nullable: false, defaultValue: 1)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ArchivoSesiones", x => new { x.GeneracionId, x.Fecha });
                    table.ForeignKey(
                        name: "FK_ArchivoSesiones_Generaciones_GeneracionId",
                        column: x => x.GeneracionId,
                        principalTable: "Generaciones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Generaciones_Anio",
                table: "Generaciones",
                column: "Anio");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ArchivoSesiones");

            migrationBuilder.DropTable(
                name: "Calendarios");

            migrationBuilder.DropTable(
                name: "Generaciones");

            migrationBuilder.DropColumn(
                name: "CreadaPor",
                table: "Sesiones");
        }
    }
}
