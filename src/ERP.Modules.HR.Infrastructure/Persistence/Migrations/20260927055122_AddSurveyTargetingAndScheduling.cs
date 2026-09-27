using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.HR.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSurveyTargetingAndScheduling : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                schema: "hr",
                table: "Surveys",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                schema: "hr",
                table: "Surveys",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Question",
                schema: "hr",
                table: "Surveys",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "ScheduledCloseDate",
                schema: "hr",
                table: "Surveys",
                type: "date",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BranchId",
                schema: "hr",
                table: "Surveys");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                schema: "hr",
                table: "Surveys");

            migrationBuilder.DropColumn(
                name: "Question",
                schema: "hr",
                table: "Surveys");

            migrationBuilder.DropColumn(
                name: "ScheduledCloseDate",
                schema: "hr",
                table: "Surveys");
        }
    }
}
