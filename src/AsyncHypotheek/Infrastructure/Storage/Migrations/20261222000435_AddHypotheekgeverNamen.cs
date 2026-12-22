using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AsyncHypotheek.Infrastructure.Storage.Migrations
{
    /// <inheritdoc />
    public partial class AddHypotheekgeverNamen : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Achternaam",
                table: "Hypotheekgevers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Voornaam",
                table: "Hypotheekgevers",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Achternaam",
                table: "Hypotheekgevers");

            migrationBuilder.DropColumn(
                name: "Voornaam",
                table: "Hypotheekgevers");
        }
    }
}
