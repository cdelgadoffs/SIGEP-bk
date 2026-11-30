using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sigep.Data.Migraciones
{
    /// <inheritdoc />
    public partial class Accesos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Usuarios",
                columns: table => new
                {
                    Id = table.Column<string>(type: "varchar(60)", unicode: false, maxLength: 60, nullable: false),
                    Expediente = table.Column<int>(type: "int", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Correo = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: true),
                    Rol = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    CreadoEn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreadoPor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModificadoEn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ModificadoPor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuarios", x => x.Id);
                    table.CheckConstraint("CK_Usuarios_Expediente", "[Expediente] > 0");
                    table.CheckConstraint("CK_Usuarios_Rol", "[Rol] IN ('administrador', 'lector')");
                });

            migrationBuilder.CreateTable(
                name: "BitacoraAccesos",
                columns: table => new
                {
                    Secuencia = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Accion = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    UsuarioId = table.Column<string>(type: "varchar(60)", unicode: false, maxLength: 60, nullable: false),
                    UsuarioNombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Expediente = table.Column<int>(type: "int", nullable: false),
                    Antes = table.Column<string>(type: "json", nullable: true),
                    Despues = table.Column<string>(type: "json", nullable: true),
                    AutorId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AutorNombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Fecha = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BitacoraAccesos", x => x.Secuencia);
                    table.ForeignKey(
                        name: "FK_BitacoraAccesos_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BitacoraAccesos_UsuarioId",
                table: "BitacoraAccesos",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_Correo",
                table: "Usuarios",
                column: "Correo",
                unique: true,
                filter: "[Correo] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_Expediente",
                table: "Usuarios",
                column: "Expediente",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BitacoraAccesos");

            migrationBuilder.DropTable(
                name: "Usuarios");
        }
    }
}
