using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.HR.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEmployeeDocumentSignature : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "RequiresSignature",
                schema: "hr",
                table: "EmployeeDocument",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "SignatureName",
                schema: "hr",
                table: "EmployeeDocument",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "SignedAt",
                schema: "hr",
                table: "EmployeeDocument",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SignedByUserId",
                schema: "hr",
                table: "EmployeeDocument",
                type: "uniqueidentifier",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RequiresSignature",
                schema: "hr",
                table: "EmployeeDocument");

            migrationBuilder.DropColumn(
                name: "SignatureName",
                schema: "hr",
                table: "EmployeeDocument");

            migrationBuilder.DropColumn(
                name: "SignedAt",
                schema: "hr",
                table: "EmployeeDocument");

            migrationBuilder.DropColumn(
                name: "SignedByUserId",
                schema: "hr",
                table: "EmployeeDocument");
        }
    }
}
