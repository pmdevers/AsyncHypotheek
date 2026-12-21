using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AsyncHypotheek.FinancieringsOpzet.Infrastructure.Storage.Migrations
{
    /// <inheritdoc />
    public partial class InitialLeningdelen : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Leningdelen",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FinancieringId = table.Column<Guid>(type: "uuid", nullable: false),
                    Startdatum = table.Column<DateOnly>(type: "date", nullable: false),
                    LooptijdMaanden = table.Column<int>(type: "integer", nullable: false),
                    RentevasteperiodeMaanden = table.Column<int>(type: "integer", nullable: false),
                    KafkaOffset = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Leningdelen", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Leningdelen_FinancieringId",
                table: "Leningdelen",
                column: "FinancieringId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Leningdelen");
        }
    }
}
