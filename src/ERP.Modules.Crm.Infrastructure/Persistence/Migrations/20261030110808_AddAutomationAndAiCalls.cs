using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Crm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAutomationAndAiCalls : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AiCallAgents",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Direction = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Goal = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AgentVoice = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AgentPersonaName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Greeting = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    MaxAttempts = table.Column<int>(type: "int", nullable: false),
                    RetryIntervalHours = table.Column<int>(type: "int", nullable: false),
                    CallWindowStart = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    CallWindowEnd = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TotalCalls = table.Column<int>(type: "int", nullable: false),
                    ConnectedCalls = table.Column<int>(type: "int", nullable: false),
                    AppointmentsBooked = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiCallAgents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AiCallLogs",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AgentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContactName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ContactPhone = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Direction = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Outcome = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DurationSeconds = table.Column<int>(type: "int", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TranscriptSummary = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    RecordingUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiCallLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AutomationFlows",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Channel = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TriggerType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TriggerKeyword = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    TriggerNoReplyHours = table.Column<int>(type: "int", nullable: true),
                    StopOnReply = table.Column<bool>(type: "bit", nullable: false),
                    TotalRuns = table.Column<int>(type: "int", nullable: false),
                    LastTriggeredAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AutomationFlows", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AutomationSteps",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FlowId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Order = table.Column<int>(type: "int", nullable: false),
                    ActionType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TemplateId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    TemplateName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    MessageBody = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    WaitMinutes = table.Column<int>(type: "int", nullable: true),
                    AgentId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AgentName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    StageId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    StageName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    LabelId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    LabelName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    TaskTitle = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AutomationSteps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AutomationSteps_AutomationFlows_FlowId",
                        column: x => x.FlowId,
                        principalSchema: "crm",
                        principalTable: "AutomationFlows",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AiCallAgents_TenantId",
                schema: "crm",
                table: "AiCallAgents",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_AiCallLogs_AgentId",
                schema: "crm",
                table: "AiCallLogs",
                column: "AgentId");

            migrationBuilder.CreateIndex(
                name: "IX_AiCallLogs_TenantId",
                schema: "crm",
                table: "AiCallLogs",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_AutomationFlows_TenantId",
                schema: "crm",
                table: "AutomationFlows",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_AutomationFlows_TenantId_Channel",
                schema: "crm",
                table: "AutomationFlows",
                columns: new[] { "TenantId", "Channel" });

            migrationBuilder.CreateIndex(
                name: "IX_AutomationSteps_FlowId",
                schema: "crm",
                table: "AutomationSteps",
                column: "FlowId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AiCallAgents",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "AiCallLogs",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "AutomationSteps",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "AutomationFlows",
                schema: "crm");
        }
    }
}
