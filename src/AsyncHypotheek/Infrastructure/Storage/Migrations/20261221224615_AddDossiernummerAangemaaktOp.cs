using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AsyncHypotheek.Infrastructure.Storage.Migrations
{
    /// <inheritdoc />
    public partial class AddDossiernummerAangemaaktOp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "AangemaaktOp",
                table: "Dossiers",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "Dossiernummer",
                table: "Dossiers",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "DossiernummerTellers",
                columns: table => new
                {
                    Jaar = table.Column<int>(type: "integer", nullable: false),
                    LaatsteVolgnummer = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DossiernummerTellers", x => x.Jaar);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Dossiers_Dossiernummer",
                table: "Dossiers",
                column: "Dossiernummer",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DossiernummerTellers");

            migrationBuilder.DropIndex(
                name: "IX_Dossiers_Dossiernummer",
                table: "Dossiers");

            migrationBuilder.DropColumn(
                name: "AangemaaktOp",
                table: "Dossiers");

            migrationBuilder.DropColumn(
                name: "Dossiernummer",
                table: "Dossiers");
        }
    }
}
