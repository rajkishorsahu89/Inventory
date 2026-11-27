using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Workflows.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkflowGaps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ── WorkflowStep: parallel, escalation, conditional branching ──────
            migrationBuilder.AddColumn<bool>(
                name: "IsParallel",
                schema: "workflows",
                table: "Steps",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "EscalateTo",
                schema: "workflows",
                table: "Steps",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StepCondition",
                schema: "workflows",
                table: "Steps",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "StepConditionValue",
                schema: "workflows",
                table: "Steps",
                type: "decimal(18,2)",
                nullable: true);

            // ── WorkflowInstance: store trigger amount for conditional branching ─
            migrationBuilder.AddColumn<decimal>(
                name: "TriggerAmount",
                schema: "workflows",
                table: "Instances",
                type: "decimal(18,2)",
                nullable: true);

            // ── WorkflowDelegations table ──────────────────────────────────────
            migrationBuilder.CreateTable(
                name: "Delegations",
                schema: "workflows",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DelegatorEmail = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DelegateEmail = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    FromDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ToDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Delegations", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Delegations_TenantId_DelegateEmail",
                schema: "workflows",
                table: "Delegations",
                columns: new[] { "TenantId", "DelegateEmail" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "Delegations", schema: "workflows");

            migrationBuilder.DropColumn(name: "IsParallel",         schema: "workflows", table: "Steps");
            migrationBuilder.DropColumn(name: "EscalateTo",         schema: "workflows", table: "Steps");
            migrationBuilder.DropColumn(name: "StepCondition",      schema: "workflows", table: "Steps");
            migrationBuilder.DropColumn(name: "StepConditionValue", schema: "workflows", table: "Steps");
            migrationBuilder.DropColumn(name: "TriggerAmount",      schema: "workflows", table: "Instances");
        }
    }
}
