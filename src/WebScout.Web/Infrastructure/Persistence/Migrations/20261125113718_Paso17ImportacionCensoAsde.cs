using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebScout.Web.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Paso17ImportacionCensoAsde : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "TutorLegalId",
                table: "Educandos",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.CreateTable(
                name: "ContactosTutorAsde",
                columns: table => new
                {
                    OrganizacionId = table.Column<Guid>(type: "uuid", nullable: false),
                    EducandoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Posicion = table.Column<int>(type: "integer", nullable: false),
                    Nombre = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    Correo = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    Telefono = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContactosTutorAsde", x => new { x.OrganizacionId, x.EducandoId, x.Posicion });
                    table.CheckConstraint("CK_ContactoTutorAsde_Posicion", "\"Posicion\" IN (1, 2)");
                    table.ForeignKey(
                        name: "FK_ContactosTutorAsde_Educandos_OrganizacionId_EducandoId",
                        columns: x => new { x.OrganizacionId, x.EducandoId },
                        principalTable: "Educandos",
                        principalColumns: new[] { "OrganizacionId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RegistrosAsde",
                columns: table => new
                {
                    OrganizacionId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonaId = table.Column<Guid>(type: "uuid", nullable: false),
                    MembresiaId = table.Column<Guid>(type: "uuid", nullable: false),
                    EducandoId = table.Column<Guid>(type: "uuid", nullable: true),
                    AdultoId = table.Column<Guid>(type: "uuid", nullable: true),
                    FechaAlta = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegistrosAsde", x => new { x.OrganizacionId, x.PersonaId });
                    table.CheckConstraint("CK_RegistroAsde_Titular", "(\"EducandoId\" IS NULL) <> (\"AdultoId\" IS NULL)");
                    table.ForeignKey(
                        name: "FK_RegistrosAsde_AspNetUsers_OrganizacionId_AdultoId",
                        columns: x => new { x.OrganizacionId, x.AdultoId },
                        principalTable: "AspNetUsers",
                        principalColumns: new[] { "OrganizacionId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RegistrosAsde_Educandos_OrganizacionId_EducandoId",
                        columns: x => new { x.OrganizacionId, x.EducandoId },
                        principalTable: "Educandos",
                        principalColumns: new[] { "OrganizacionId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosAsde_OrganizacionId_AdultoId",
                table: "RegistrosAsde",
                columns: new[] { "OrganizacionId", "AdultoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosAsde_OrganizacionId_EducandoId",
                table: "RegistrosAsde",
                columns: new[] { "OrganizacionId", "EducandoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosAsde_OrganizacionId_MembresiaId",
                table: "RegistrosAsde",
                columns: new[] { "OrganizacionId", "MembresiaId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF EXISTS (SELECT 1 FROM "RegistrosAsde") OR EXISTS (SELECT 1 FROM "ContactosTutorAsde")
                        OR EXISTS (SELECT 1 FROM "Educandos" WHERE "TutorLegalId" IS NULL) THEN
                        RAISE EXCEPTION 'La reversión eliminaría datos importados o dejaría educandos sin tutor. Restaure una copia anterior.';
                    END IF;
                END $$;
                """);

            migrationBuilder.DropTable(
                name: "ContactosTutorAsde");

            migrationBuilder.DropTable(
                name: "RegistrosAsde");

            migrationBuilder.AlterColumn<Guid>(
                name: "TutorLegalId",
                table: "Educandos",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
