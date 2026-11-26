using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebScout.Web.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Paso16CensoSecretaria : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "FechaBaja",
                table: "Educandos",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MotivoBaja",
                table: "Educandos",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Educandos_OrganizacionId_Id",
                table: "Educandos",
                columns: new[] { "OrganizacionId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_AspNetUsers_OrganizacionId_Id",
                table: "AspNetUsers",
                columns: new[] { "OrganizacionId", "Id" });

            migrationBuilder.CreateTable(
                name: "InscripcionesRonda",
                columns: table => new
                {
                    EducandoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Ronda = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    OrganizacionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Rama = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InscripcionesRonda", x => new { x.EducandoId, x.Ronda });
                    table.ForeignKey(
                        name: "FK_InscripcionesRonda_Educandos_OrganizacionId_EducandoId",
                        columns: x => new { x.OrganizacionId, x.EducandoId },
                        principalTable: "Educandos",
                        principalColumns: new[] { "OrganizacionId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NumerosSocioAsde",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizacionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Numero = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    EducandoId = table.Column<Guid>(type: "uuid", nullable: true),
                    AdultoId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NumerosSocioAsde", x => x.Id);
                    table.CheckConstraint("CK_NumeroSocioAsde_Titular", "(\"EducandoId\" IS NULL) <> (\"AdultoId\" IS NULL)");
                    table.ForeignKey(
                        name: "FK_NumerosSocioAsde_AspNetUsers_OrganizacionId_AdultoId",
                        columns: x => new { x.OrganizacionId, x.AdultoId },
                        principalTable: "AspNetUsers",
                        principalColumns: new[] { "OrganizacionId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_NumerosSocioAsde_Educandos_OrganizacionId_EducandoId",
                        columns: x => new { x.OrganizacionId, x.EducandoId },
                        principalTable: "Educandos",
                        principalColumns: new[] { "OrganizacionId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TutelasEducandos",
                columns: table => new
                {
                    EducandoId = table.Column<Guid>(type: "uuid", nullable: false),
                    TutorId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizacionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Vinculo = table.Column<int>(type: "integer", nullable: false),
                    AccesoPortal = table.Column<bool>(type: "boolean", nullable: false),
                    AutorizaActividades = table.Column<bool>(type: "boolean", nullable: false),
                    RecibeComunicaciones = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TutelasEducandos", x => new { x.EducandoId, x.TutorId });
                    table.ForeignKey(
                        name: "FK_TutelasEducandos_AspNetUsers_OrganizacionId_TutorId",
                        columns: x => new { x.OrganizacionId, x.TutorId },
                        principalTable: "AspNetUsers",
                        principalColumns: new[] { "OrganizacionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TutelasEducandos_Educandos_OrganizacionId_EducandoId",
                        columns: x => new { x.OrganizacionId, x.EducandoId },
                        principalTable: "Educandos",
                        principalColumns: new[] { "OrganizacionId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InscripcionesRonda_OrganizacionId_EducandoId",
                table: "InscripcionesRonda",
                columns: new[] { "OrganizacionId", "EducandoId" });

            migrationBuilder.CreateIndex(
                name: "IX_InscripcionesRonda_OrganizacionId_Ronda",
                table: "InscripcionesRonda",
                columns: new[] { "OrganizacionId", "Ronda" });

            migrationBuilder.CreateIndex(
                name: "IX_NumerosSocioAsde_OrganizacionId_AdultoId",
                table: "NumerosSocioAsde",
                columns: new[] { "OrganizacionId", "AdultoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NumerosSocioAsde_OrganizacionId_EducandoId",
                table: "NumerosSocioAsde",
                columns: new[] { "OrganizacionId", "EducandoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NumerosSocioAsde_OrganizacionId_Numero",
                table: "NumerosSocioAsde",
                columns: new[] { "OrganizacionId", "Numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TutelasEducandos_OrganizacionId_EducandoId",
                table: "TutelasEducandos",
                columns: new[] { "OrganizacionId", "EducandoId" });

            migrationBuilder.CreateIndex(
                name: "IX_TutelasEducandos_OrganizacionId_TutorId",
                table: "TutelasEducandos",
                columns: new[] { "OrganizacionId", "TutorId" });

            migrationBuilder.Sql("""
                INSERT INTO "TutelasEducandos" ("EducandoId", "TutorId", "OrganizacionId", "Vinculo",
                    "AccesoPortal", "AutorizaActividades", "RecibeComunicaciones")
                SELECT e."Id", e."TutorLegalId", e."OrganizacionId", 0, TRUE, TRUE, TRUE
                FROM "Educandos" e
                JOIN "AspNetUsers" u ON u."Id" = e."TutorLegalId" AND u."OrganizacionId" = e."OrganizacionId";

                INSERT INTO "InscripcionesRonda" ("EducandoId", "Ronda", "OrganizacionId", "Rama")
                SELECT e."Id", COALESCE(NULLIF(c."RondaSolarActiva", ''), '2026/2027'), e."OrganizacionId", e."RamaActual"
                FROM "Educandos" e
                LEFT JOIN "ConfiguracionesGrupo" c ON c."OrganizacionId" = e."OrganizacionId"
                WHERE e."Activo";

                WITH bajas AS (
                    SELECT DISTINCT ON ("OrganizacionId", "RecursoId") "OrganizacionId", "RecursoId",
                        "FechaCreacionUtc", "Detalles"
                    FROM "RegistrosAuditoria"
                    WHERE "Accion" = 'EducandoBaja' AND "TipoRecurso" = 'Educando'
                    ORDER BY "OrganizacionId", "RecursoId", "FechaCreacionUtc" DESC, "Id"
                )
                UPDATE "Educandos" e
                SET "FechaBaja" = (b."FechaCreacionUtc" AT TIME ZONE 'UTC')::date,
                    "MotivoBaja" = LEFT(NULLIF(SUBSTRING(b."Detalles" FROM '\. Motivo: (.*)'), ''), 500)
                FROM bajas b
                WHERE NOT e."Activo" AND e."OrganizacionId" = b."OrganizacionId" AND e."Id"::text = b."RecursoId";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InscripcionesRonda");

            migrationBuilder.DropTable(
                name: "NumerosSocioAsde");

            migrationBuilder.DropTable(
                name: "TutelasEducandos");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Educandos_OrganizacionId_Id",
                table: "Educandos");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_AspNetUsers_OrganizacionId_Id",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "FechaBaja",
                table: "Educandos");

            migrationBuilder.DropColumn(
                name: "MotivoBaja",
                table: "Educandos");
        }
    }
}
