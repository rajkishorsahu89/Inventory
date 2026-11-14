using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Workflows.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkflowInstanceSubmitter : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "SubmittedByUserId",
                schema: "workflows",
                table: "Instances",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "StepStartedAt",
                schema: "workflows",
                table: "Instances",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SubmittedByUserId",
                schema: "workflows",
                table: "Instances");

            migrationBuilder.DropColumn(
                name: "StepStartedAt",
                schema: "workflows",
                table: "Instances");
        }
    }
}
