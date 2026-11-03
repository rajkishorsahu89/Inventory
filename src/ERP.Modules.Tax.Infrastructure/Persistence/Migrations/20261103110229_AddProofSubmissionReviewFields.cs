using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Tax.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProofSubmissionReviewFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Status",
                schema: "tax",
                table: "EmployeeProofSubmissions",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.AddColumn<string>(
                name: "ReviewNotes",
                schema: "tax",
                table: "EmployeeProofSubmissions",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReviewedAt",
                schema: "tax",
                table: "EmployeeProofSubmissions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReviewedByUserId",
                schema: "tax",
                table: "EmployeeProofSubmissions",
                type: "uniqueidentifier",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReviewNotes",
                schema: "tax",
                table: "EmployeeProofSubmissions");

            migrationBuilder.DropColumn(
                name: "ReviewedAt",
                schema: "tax",
                table: "EmployeeProofSubmissions");

            migrationBuilder.DropColumn(
                name: "ReviewedByUserId",
                schema: "tax",
                table: "EmployeeProofSubmissions");

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                schema: "tax",
                table: "EmployeeProofSubmissions",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30);
        }
    }
}
