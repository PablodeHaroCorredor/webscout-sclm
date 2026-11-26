using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebScout.Web.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Paso19RamaPedidosMaterial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Rama",
                table: "PedidosMaterial",
                type: "integer",
                nullable: true);

            // Los pedidos familiares y los valores históricos sin rama quedan reservados al alcance global.
            migrationBuilder.Sql("""
                UPDATE "PedidosMaterial"
                SET "Rama" = CASE "RamaEducativa"
                    WHEN 'Castores' THEN 1
                    WHEN 'Manada' THEN 2
                    WHEN 'Tropa' THEN 3
                    WHEN 'Escultas' THEN 4
                    WHEN 'Clan' THEN 5
                    ELSE NULL
                END
                WHERE "EducandoId" IS NOT NULL;
                """);

            migrationBuilder.DropColumn(
                name: "RamaEducativa",
                table: "PedidosMaterial");

            migrationBuilder.CreateIndex(
                name: "IX_PedidosMaterial_OrganizacionId_Rama",
                table: "PedidosMaterial",
                columns: new[] { "OrganizacionId", "Rama" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PedidosMaterial_OrganizacionId_Rama",
                table: "PedidosMaterial");

            migrationBuilder.AddColumn<string>(
                name: "RamaEducativa",
                table: "PedidosMaterial",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE "PedidosMaterial"
                SET "RamaEducativa" = CASE "Rama"
                    WHEN 1 THEN 'Castores'
                    WHEN 2 THEN 'Manada'
                    WHEN 3 THEN 'Tropa'
                    WHEN 4 THEN 'Escultas'
                    WHEN 5 THEN 'Clan'
                    ELSE NULL
                END;
                """);

            migrationBuilder.DropColumn(
                name: "Rama",
                table: "PedidosMaterial");
        }
    }
}
