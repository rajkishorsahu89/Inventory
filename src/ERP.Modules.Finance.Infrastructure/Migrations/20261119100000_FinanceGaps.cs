using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Finance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FinanceGaps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Add ApprovalStatus and ApprovalRejectionReason to JournalEntries
            migrationBuilder.AlterColumn<string>(
                name: "Status",
                schema: "finance",
                table: "JournalEntries",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(10)",
                oldMaxLength: 10);

            migrationBuilder.AddColumn<string>(
                name: "ApprovalStatus",
                schema: "finance",
                table: "JournalEntries",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "None");

            migrationBuilder.AddColumn<string>(
                name: "ApprovalRejectionReason",
                schema: "finance",
                table: "JournalEntries",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            // Add attachment columns to ExpenseClaims
            migrationBuilder.AddColumn<string>(
                name: "AttachmentFileName",
                schema: "finance",
                table: "ExpenseClaims",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AttachmentStorageKey",
                schema: "finance",
                table: "ExpenseClaims",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AttachmentContentType",
                schema: "finance",
                table: "ExpenseClaims",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            // Create FinancialPeriods table
            migrationBuilder.CreateTable(
                name: "FinancialPeriods",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    Month = table.Column<int>(type: "int", nullable: false),
                    IsClosed = table.Column<bool>(type: "bit", nullable: false),
                    ClosedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ClosedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinancialPeriods", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FinancialPeriods_TenantId_Year_Month",
                schema: "finance",
                table: "FinancialPeriods",
                columns: new[] { "TenantId", "Year", "Month" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "FinancialPeriods", schema: "finance");

            migrationBuilder.DropColumn(name: "ApprovalStatus", schema: "finance", table: "JournalEntries");
            migrationBuilder.DropColumn(name: "ApprovalRejectionReason", schema: "finance", table: "JournalEntries");
            migrationBuilder.DropColumn(name: "AttachmentFileName", schema: "finance", table: "ExpenseClaims");
            migrationBuilder.DropColumn(name: "AttachmentStorageKey", schema: "finance", table: "ExpenseClaims");
            migrationBuilder.DropColumn(name: "AttachmentContentType", schema: "finance", table: "ExpenseClaims");

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                schema: "finance",
                table: "JournalEntries",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);
        }
    }
}
