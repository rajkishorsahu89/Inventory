using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Crm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMoveStageAndIGComments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "LastInboundAt",
                schema: "crm",
                table: "Conversations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AutomationFlowTriggerLogs",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FlowId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConversationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TriggerType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TriggeredAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AutomationFlowTriggerLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PendingAutomationSteps",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FlowId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConversationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExternalId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Channel = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    StepOrder = table.Column<int>(type: "int", nullable: false),
                    ActionType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TemplateId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MessageBody = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    AgentId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AgentName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    LabelId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    LabelName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    StageId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TaskTitle = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DueAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ProcessedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Cancelled = table.Column<bool>(type: "bit", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PendingAutomationSteps", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AutomationFlowTriggerLogs_FlowId_ConversationId_TriggeredAt",
                schema: "crm",
                table: "AutomationFlowTriggerLogs",
                columns: new[] { "FlowId", "ConversationId", "TriggeredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AutomationFlowTriggerLogs_TenantId",
                schema: "crm",
                table: "AutomationFlowTriggerLogs",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_PendingAutomationSteps_ConversationId",
                schema: "crm",
                table: "PendingAutomationSteps",
                column: "ConversationId");

            migrationBuilder.CreateIndex(
                name: "IX_PendingAutomationSteps_ProcessedAt_DueAt_Cancelled",
                schema: "crm",
                table: "PendingAutomationSteps",
                columns: new[] { "ProcessedAt", "DueAt", "Cancelled" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AutomationFlowTriggerLogs",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "PendingAutomationSteps",
                schema: "crm");

            migrationBuilder.DropColumn(
                name: "LastInboundAt",
                schema: "crm",
                table: "Conversations");
        }
    }
}
