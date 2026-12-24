using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AsyncHypotheek.Adviseur.Infrastructure.Storage.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "adviseur_profielen",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    email = table.Column<string>(type: "text", nullable: false),
                    voornaam = table.Column<string>(type: "text", nullable: false),
                    achternaam = table.Column<string>(type: "text", nullable: false),
                    actief = table.Column<bool>(type: "boolean", nullable: false),
                    bijgewerkt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_adviseur_profielen", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "dossiers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    dossiernummer = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    aangemaakt_op = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    regiseur_id = table.Column<Guid>(type: "uuid", nullable: false),
                    regiseur_naam = table.Column<string>(type: "text", nullable: false),
                    regiseur_inactief = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    hypotheekgever_id = table.Column<Guid>(type: "uuid", nullable: true),
                    hypotheekgever_naam = table.Column<string>(type: "text", nullable: false),
                    hypotheekgever_achternaam = table.Column<string>(type: "text", nullable: false),
                    aantal_financieringen = table.Column<int>(type: "integer", nullable: false),
                    versie = table.Column<long>(type: "bigint", nullable: false, defaultValue: 0L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dossiers", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "hypotheekgever_namen",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    naam = table.Column<string>(type: "text", nullable: false),
                    achternaam = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_hypotheekgever_namen", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_dossiers_dossiernummer",
                table: "dossiers",
                column: "dossiernummer",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_dossiers_hypotheekgever_id",
                table: "dossiers",
                column: "hypotheekgever_id");

            migrationBuilder.CreateIndex(
                name: "IX_dossiers_regiseur_id",
                table: "dossiers",
                column: "regiseur_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "adviseur_profielen");

            migrationBuilder.DropTable(
                name: "dossiers");

            migrationBuilder.DropTable(
                name: "hypotheekgever_namen");
        }
    }
}
