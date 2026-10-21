using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sigep.Data.Migraciones
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Catalogos",
                columns: table => new
                {
                    Catalogo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Id = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Orden = table.Column<int>(type: "int", nullable: false),
                    Datos = table.Column<string>(type: "json", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Catalogos", x => new { x.Catalogo, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "Sesiones",
                columns: table => new
                {
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    Tipo = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Celebrada = table.Column<bool>(type: "bit", nullable: false),
                    CelebradaEn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    NumeroAncla = table.Column<int>(type: "int", nullable: true),
                    ListaCerrada = table.Column<bool>(type: "bit", nullable: false),
                    HoraInicio = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    HoraFin = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FijosTratados = table.Column<string>(type: "json", nullable: true),
                    CreadaEn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sesiones", x => x.Fecha);
                    table.CheckConstraint("CK_Sesiones_Tipo", "[Tipo] IN ('ordinaria', 'extraordinaria')");
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Catalogos");

            migrationBuilder.DropTable(
                name: "Sesiones");
        }
    }
}
