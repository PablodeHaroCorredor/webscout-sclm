using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebScout.Web.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Paso18PertenenciaEInvitacionTutor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "FechaEfectiva",
                table: "RegistrosAuditoria",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Origen",
                table: "RegistrosAuditoria",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TutorVinculadoId",
                table: "ContactosTutorAsde",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "InvitacionesTutor",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizacionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Correo = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    CorreoNormalizado = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    Nombre = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Telefono = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    Huella = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CaducaUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AceptadaUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TutorId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvitacionesTutor", x => x.Id);
                    table.UniqueConstraint("AK_InvitacionesTutor_OrganizacionId_Id", x => new { x.OrganizacionId, x.Id });
                    table.ForeignKey(
                        name: "FK_InvitacionesTutor_AspNetUsers_OrganizacionId_TutorId",
                        columns: x => new { x.OrganizacionId, x.TutorId },
                        principalTable: "AspNetUsers",
                        principalColumns: new[] { "OrganizacionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PeriodosPertenencia",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizacionId = table.Column<Guid>(type: "uuid", nullable: false),
                    EducandoId = table.Column<Guid>(type: "uuid", nullable: true),
                    AdultoId = table.Column<Guid>(type: "uuid", nullable: true),
                    FechaAlta = table.Column<DateOnly>(type: "date", nullable: true),
                    FechaBaja = table.Column<DateOnly>(type: "date", nullable: true),
                    MotivoBaja = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Vigente = table.Column<bool>(type: "boolean", nullable: false),
                    OrigenAlta = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PeriodosPertenencia", x => x.Id);
                    table.CheckConstraint("CK_PeriodoPertenencia_Fechas", "(NOT \"Vigente\" OR \"FechaBaja\" IS NULL) AND (\"FechaBaja\" IS NULL OR \"FechaAlta\" IS NULL OR \"FechaBaja\" >= \"FechaAlta\")");
                    table.CheckConstraint("CK_PeriodoPertenencia_Titular", "(\"EducandoId\" IS NULL) <> (\"AdultoId\" IS NULL)");
                    table.ForeignKey(
                        name: "FK_PeriodosPertenencia_AspNetUsers_OrganizacionId_AdultoId",
                        columns: x => new { x.OrganizacionId, x.AdultoId },
                        principalTable: "AspNetUsers",
                        principalColumns: new[] { "OrganizacionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PeriodosPertenencia_Educandos_OrganizacionId_EducandoId",
                        columns: x => new { x.OrganizacionId, x.EducandoId },
                        principalTable: "Educandos",
                        principalColumns: new[] { "OrganizacionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TutelasInvitadas",
                columns: table => new
                {
                    InvitacionId = table.Column<Guid>(type: "uuid", nullable: false),
                    EducandoId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizacionId = table.Column<Guid>(type: "uuid", nullable: false),
                    PosicionContacto = table.Column<int>(type: "integer", nullable: false),
                    Vinculo = table.Column<int>(type: "integer", nullable: false),
                    AutorizaActividades = table.Column<bool>(type: "boolean", nullable: false),
                    RecibeComunicaciones = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TutelasInvitadas", x => new { x.InvitacionId, x.EducandoId });
                    table.ForeignKey(
                        name: "FK_TutelasInvitadas_ContactosTutorAsde_OrganizacionId_Educando~",
                        columns: x => new { x.OrganizacionId, x.EducandoId, x.PosicionContacto },
                        principalTable: "ContactosTutorAsde",
                        principalColumns: new[] { "OrganizacionId", "EducandoId", "Posicion" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TutelasInvitadas_InvitacionesTutor_OrganizacionId_Invitacio~",
                        columns: x => new { x.OrganizacionId, x.InvitacionId },
                        principalTable: "InvitacionesTutor",
                        principalColumns: new[] { "OrganizacionId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ContactosTutorAsde_OrganizacionId_TutorVinculadoId",
                table: "ContactosTutorAsde",
                columns: new[] { "OrganizacionId", "TutorVinculadoId" });

            migrationBuilder.CreateIndex(
                name: "IX_InvitacionesTutor_OrganizacionId_CorreoNormalizado",
                table: "InvitacionesTutor",
                columns: new[] { "OrganizacionId", "CorreoNormalizado" },
                unique: true,
                filter: "\"AceptadaUtc\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_InvitacionesTutor_OrganizacionId_Huella",
                table: "InvitacionesTutor",
                columns: new[] { "OrganizacionId", "Huella" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InvitacionesTutor_OrganizacionId_TutorId",
                table: "InvitacionesTutor",
                columns: new[] { "OrganizacionId", "TutorId" });

            migrationBuilder.CreateIndex(
                name: "IX_PeriodosPertenencia_OrganizacionId_AdultoId",
                table: "PeriodosPertenencia",
                columns: new[] { "OrganizacionId", "AdultoId" },
                unique: true,
                filter: "\"Vigente\" AND \"AdultoId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PeriodosPertenencia_OrganizacionId_EducandoId",
                table: "PeriodosPertenencia",
                columns: new[] { "OrganizacionId", "EducandoId" },
                unique: true,
                filter: "\"Vigente\" AND \"EducandoId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TutelasInvitadas_OrganizacionId_EducandoId",
                table: "TutelasInvitadas",
                columns: new[] { "OrganizacionId", "EducandoId" });

            migrationBuilder.CreateIndex(
                name: "IX_TutelasInvitadas_OrganizacionId_EducandoId_PosicionContacto",
                table: "TutelasInvitadas",
                columns: new[] { "OrganizacionId", "EducandoId", "PosicionContacto" });

            migrationBuilder.CreateIndex(
                name: "IX_TutelasInvitadas_OrganizacionId_InvitacionId",
                table: "TutelasInvitadas",
                columns: new[] { "OrganizacionId", "InvitacionId" });

            migrationBuilder.AddForeignKey(
                name: "FK_ContactosTutorAsde_AspNetUsers_OrganizacionId_TutorVinculad~",
                table: "ContactosTutorAsde",
                columns: new[] { "OrganizacionId", "TutorVinculadoId" },
                principalTable: "AspNetUsers",
                principalColumns: new[] { "OrganizacionId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql("""
                INSERT INTO "PeriodosPertenencia" ("Id", "OrganizacionId", "EducandoId", "AdultoId", "FechaAlta",
                    "FechaBaja", "MotivoBaja", "Vigente", "OrigenAlta")
                SELECT gen_random_uuid(), e."OrganizacionId", e."Id", NULL,
                    CASE WHEN NOT e."Activo" AND r."FechaAlta" > e."FechaBaja" THEN NULL ELSE r."FechaAlta" END,
                    CASE WHEN NOT e."Activo" THEN e."FechaBaja" END,
                    CASE WHEN NOT e."Activo" THEN e."MotivoBaja" END,
                    e."Activo", CASE WHEN r."PersonaId" IS NULL THEN 'Histórico' ELSE 'ASDE' END
                FROM "Educandos" e
                LEFT JOIN "RegistrosAsde" r ON r."OrganizacionId" = e."OrganizacionId" AND r."EducandoId" = e."Id";

                INSERT INTO "PeriodosPertenencia" ("Id", "OrganizacionId", "AdultoId", "FechaAlta", "Vigente", "OrigenAlta")
                SELECT gen_random_uuid(), "OrganizacionId", "AdultoId", "FechaAlta", TRUE, 'ASDE'
                FROM "RegistrosAsde" WHERE "AdultoId" IS NOT NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF EXISTS (SELECT 1 FROM "InvitacionesTutor")
                        OR EXISTS (SELECT 1 FROM "ContactosTutorAsde" WHERE "TutorVinculadoId" IS NOT NULL)
                        OR EXISTS (SELECT 1 FROM "RegistrosAuditoria" WHERE "Origen" IS NOT NULL) THEN
                        RAISE EXCEPTION 'La reversión eliminaría historial de pertenencia o invitaciones. Restaure una copia anterior.';
                    END IF;
                END $$;
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_ContactosTutorAsde_AspNetUsers_OrganizacionId_TutorVinculad~",
                table: "ContactosTutorAsde");

            migrationBuilder.DropTable(
                name: "PeriodosPertenencia");

            migrationBuilder.DropTable(
                name: "TutelasInvitadas");

            migrationBuilder.DropTable(
                name: "InvitacionesTutor");

            migrationBuilder.DropIndex(
                name: "IX_ContactosTutorAsde_OrganizacionId_TutorVinculadoId",
                table: "ContactosTutorAsde");

            migrationBuilder.DropColumn(
                name: "FechaEfectiva",
                table: "RegistrosAuditoria");

            migrationBuilder.DropColumn(
                name: "Origen",
                table: "RegistrosAuditoria");

            migrationBuilder.DropColumn(
                name: "TutorVinculadoId",
                table: "ContactosTutorAsde");
        }
    }
}
