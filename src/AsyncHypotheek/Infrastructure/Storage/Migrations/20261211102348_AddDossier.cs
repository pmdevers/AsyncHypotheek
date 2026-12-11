using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AsyncHypotheek.Infrastructure.Storage.Migrations
{
    /// <inheritdoc />
    public partial class AddDossier : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Dossiers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RegiseurId = table.Column<Guid>(type: "uuid", nullable: false),
                    HypotheekgeverId = table.Column<Guid>(type: "uuid", nullable: false),
                    Financieringen = table.Column<string>(type: "jsonb", nullable: false),
                    KafkaOffset = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dossiers", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Dossiers");
        }
    }
}
