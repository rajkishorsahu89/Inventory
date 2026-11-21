using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Purchasing.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPurchasingGaps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Add supplier rating fields
            migrationBuilder.AddColumn<double>(
                name: "AverageRating",
                schema: "purchasing",
                table: "Suppliers",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RatingCount",
                schema: "purchasing",
                table: "Suppliers",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // Add PO acknowledgement fields
            migrationBuilder.AddColumn<DateTime>(
                name: "AcknowledgedAt",
                schema: "purchasing",
                table: "PurchaseOrders",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AcknowledgementNote",
                schema: "purchasing",
                table: "PurchaseOrders",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            // Supplier ratings table
            migrationBuilder.CreateTable(
                name: "SupplierRatings",
                schema: "purchasing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SupplierId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SupplierName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    GrnId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    GrnNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Score = table.Column<int>(type: "int", nullable: false),
                    Comment = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplierRatings", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierRatings_SupplierId",
                schema: "purchasing",
                table: "SupplierRatings",
                column: "SupplierId");

            // Supplier payment schedules table
            migrationBuilder.CreateTable(
                name: "SupplierPaymentSchedules",
                schema: "purchasing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InvoiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    InvoiceNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SupplierId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SupplierName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ScheduledDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplierPaymentSchedules", x => x.Id);
                });

            // Purchase budgets table
            migrationBuilder.CreateTable(
                name: "PurchaseBudgets",
                schema: "purchasing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    Month = table.Column<int>(type: "int", nullable: false),
                    BudgetAmount = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchaseBudgets", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseBudgets_TenantId_Year_Month",
                schema: "purchasing",
                table: "PurchaseBudgets",
                columns: new[] { "TenantId", "Year", "Month" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "SupplierRatings", schema: "purchasing");
            migrationBuilder.DropTable(name: "SupplierPaymentSchedules", schema: "purchasing");
            migrationBuilder.DropTable(name: "PurchaseBudgets", schema: "purchasing");

            migrationBuilder.DropColumn(name: "AverageRating", schema: "purchasing", table: "Suppliers");
            migrationBuilder.DropColumn(name: "RatingCount", schema: "purchasing", table: "Suppliers");
            migrationBuilder.DropColumn(name: "AcknowledgedAt", schema: "purchasing", table: "PurchaseOrders");
            migrationBuilder.DropColumn(name: "AcknowledgementNote", schema: "purchasing", table: "PurchaseOrders");
        }
    }
}
