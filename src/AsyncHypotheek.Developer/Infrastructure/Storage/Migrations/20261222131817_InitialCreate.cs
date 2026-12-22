using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AsyncHypotheek.Developer.Infrastructure.Storage.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DeveloperWorkflows",
                columns: table => new
                {
                    WorkflowId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActionKey = table.Column<string>(type: "text", nullable: false),
                    ActionVersion = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastUpdated = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    Terminal = table.Column<bool>(type: "boolean", nullable: false),
                    ReconciliationPending = table.Column<bool>(type: "boolean", nullable: false),
                    MedewerkerId = table.Column<string>(type: "text", nullable: true),
                    IdempotencyKey = table.Column<string>(type: "text", nullable: true),
                    CorrelationId = table.Column<string>(type: "text", nullable: true),
                    LastErrorCode = table.Column<string>(type: "text", nullable: true),
                    LastSummary = table.Column<string>(type: "text", nullable: true),
                    CommandPayload = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeveloperWorkflows", x => x.WorkflowId);
                });

            migrationBuilder.CreateTable(
                name: "DeveloperWorkflowSteps",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkflowId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    ObservedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Topic = table.Column<string>(type: "text", nullable: false),
                    EventType = table.Column<string>(type: "text", nullable: true),
                    MessageId = table.Column<string>(type: "text", nullable: true),
                    Partition = table.Column<int>(type: "integer", nullable: true),
                    Offset = table.Column<long>(type: "bigint", nullable: true),
                    Payload = table.Column<string>(type: "text", nullable: false),
                    Summary = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeveloperWorkflowSteps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DeveloperWorkflowSteps_DeveloperWorkflows_WorkflowId",
                        column: x => x.WorkflowId,
                        principalTable: "DeveloperWorkflows",
                        principalColumn: "WorkflowId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DeveloperWorkflows_ActionKey_CreatedAt",
                table: "DeveloperWorkflows",
                columns: new[] { "ActionKey", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_DeveloperWorkflows_ActionKey_IdempotencyKey",
                table: "DeveloperWorkflows",
                columns: new[] { "ActionKey", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DeveloperWorkflows_LastUpdated",
                table: "DeveloperWorkflows",
                column: "LastUpdated");

            migrationBuilder.CreateIndex(
                name: "IX_DeveloperWorkflowSteps_WorkflowId_ObservedAt",
                table: "DeveloperWorkflowSteps",
                columns: new[] { "WorkflowId", "ObservedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DeveloperWorkflowSteps");

            migrationBuilder.DropTable(
                name: "DeveloperWorkflows");
        }
    }
}
