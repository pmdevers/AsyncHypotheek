using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AsyncHypotheek.Infrastructure.Storage.Migrations
{
    /// <inheritdoc />
    public partial class RemoveDossiernummerTeller : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DossiernummerTellers");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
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
        }
    }
}
